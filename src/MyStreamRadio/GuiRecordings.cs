#region Copyright (C) 2005-2010 Team MediaPortal

/* 
 *	Copyright (C) 2005-2010 Team MediaPortal
 *	http://www.team-mediaportal.com
 *
 *  This Program is free software; you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation; either version 2, or (at your option)
 *  any later version.
 *   
 *  This Program is distributed in the hope that it will be useful,
 *  but WITHOUT ANY WARRANTY; without even the implied warranty of
 *  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
 *  GNU General Public License for more details.
 *   
 *  You should have received a copy of the GNU General Public License
 *  along with GNU Make; see the file COPYING.  If not, write to
 *  the Free Software Foundation, 675 Mass Ave, Cambridge, MA 02139, USA. 
 *  http://www.gnu.org/copyleft/gpl.html
 *
 */

#endregion

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Text;
using System.Text.RegularExpressions;
using System.Globalization;

using MediaPortal.GUI.Library;
using MediaPortal.Player;
using MediaPortal.Util;
using MediaPortal.Dialogs;
using MediaPortal.Playlists;
using System.Xml;
using System.Xml.Serialization;
using System.IO;
using System.Data;
using Action = MediaPortal.GUI.Library.Action;

namespace MediaPortal.GUI.MyStreamRadio
{
  public class GuiRecordings : GUIWindow, IComparer<GUIListItem>
  {
    #region MapSettings class
    [Serializable]
    public class MapSettings
    {
      protected int _SortBy;
      protected int _ViewAs;
      protected bool _SortAscending;

      public MapSettings()
      {
        // Set default view
        _SortBy = (int)SortMethod.Date;
        _ViewAs = (int)View.BigIcons;
        _SortAscending = false;
      }

      [XmlElement("SortBy")]
      public int SortBy
      {
        get { return _SortBy; }
        set { _SortBy = value; }
      }

      [XmlElement("ViewAs")]
      public int ViewAs
      {
        get { return _ViewAs; }
        set { _ViewAs = value; }
      }

      [XmlElement("SortAscending")]
      public bool SortAscending
      {
        get { return _SortAscending; }
        set { _SortAscending = value; }
      }
    }
    #endregion

    #region Base variables
    enum SortMethod
    {
      Name = 0,
      Date = 1,
      Size = 2
    }

    enum View
    {
      List = 0,
      Icons = 1,
      BigIcons = 2,
      Albums = 3,
      Filmstrip = 4,
    }

    private const int GUIRecordingsFacadeID = 50;
    #endregion

    #region Skin
    [SkinControlAttribute(50)]
    protected GUIFacadeControl facadeView = null;
    [SkinControlAttribute(2)]
    protected GUIButtonControl btnViewAs = null;
    [SkinControlAttribute(3)]
    protected GUISortButtonControl btnSortBy = null;

    public const int WindowID = 15634331;
    #endregion

    #region Constructor
    public GuiRecordings()
    {
      GetID = (int)GuiRecordings.WindowID;
    }
    #endregion

    #region Private Variables

    private static VirtualDirectory recDirectory = new VirtualDirectory();
    private static string RecDir = String.Empty;

    MapSettings mapSettings = new MapSettings();

    int selectedItemIndex = -1;
    GUIListItem selectedListItem = null;

    #endregion

    #region Private Enumerations
    enum Controls
    {
      List = 50
    }
    #endregion

    #region Overrides
    public override bool Init()
    {
      LoadSettings();
      return Load(GUIGraphicsContext.Skin + @"\mystreamradio_recs.xml");
    }

    public override void OnAction(Action action)
    {
      switch (action.wID)
      {
        case Action.ActionType.ACTION_PREVIOUS_MENU:
          {
            GUIWindowManager.ShowPreviousWindow();
            return;
          }
      }

      base.OnAction(action);
    }

    protected override void OnClicked(int controlId, GUIControl control, Action.ActionType actionType)
    {
      base.OnClicked(controlId, control, actionType);
      if (control == btnViewAs)
      {
        switch ((View)mapSettings.ViewAs)
        {
          case View.List:
            mapSettings.ViewAs = (int)View.Icons;
            break;
          case View.Icons:
            mapSettings.ViewAs = (int)View.BigIcons;
            break;
          case View.BigIcons:
            // skipping filmstrip and albums - not needed..
            //mapSettings.ViewAs = (int)View.Filmstrip;
            mapSettings.ViewAs = (int)View.List;
            break;
          case View.Albums:
            mapSettings.ViewAs = (int)View.Filmstrip;
            break;
          case View.Filmstrip:
            mapSettings.ViewAs = (int)View.List;
            break;
        }
        ShowThumbPanel();
        GUIControl.FocusControl(GetID, control.GetID);
      }
      if (control == btnSortBy) // sort by
      {
        switch ((SortMethod)mapSettings.SortBy)
        {
          case SortMethod.Name:
            mapSettings.SortBy = (int)SortMethod.Date;
            break;
          case SortMethod.Date:
            mapSettings.SortBy = (int)SortMethod.Size;
            break;
          case SortMethod.Size:
            mapSettings.SortBy = (int)SortMethod.Name;
            break;
        }
        OnSort();
        GUIControl.FocusControl(GetID, control.GetID);
      }

    }

    protected override void OnPageLoad()
    {
      base.OnPageLoad();

      if (facadeView == null)
      {
        facadeView = new GUIFacadeControl(GetID);
      }

      ShowThumbPanel();
      btnSortBy.SortChanged += new SortEventHandler(SortChanged);
    }

    protected override void OnPageDestroy(int newWindowId)
    {
      selectedItemIndex = facadeView.SelectedListItemIndex;
      //SaveSettings();

      base.OnPageDestroy(newWindowId);
    }

    public override bool OnMessage(GUIMessage message)
    {
      switch (message.Message)
      {
        case GUIMessage.MessageType.GUI_MSG_WINDOW_INIT:
          {
            base.OnMessage(message);
            GUIPropertyManager.SetProperty("#currentmodule", "StreamRadio Recordings");
            FillRecordings();
            OnSort();
            return true;
          }
        case GUIMessage.MessageType.GUI_MSG_CLICKED:
          {
            //get sender control
            base.OnMessage(message);
            int iControl = message.SenderControlId;

            if (iControl == (int)Controls.List)
            {
              GUIMessage msg = new GUIMessage(GUIMessage.MessageType.GUI_MSG_ITEM_SELECTED, GetID, 0, iControl, 0, 0, null);
              OnMessage(msg);
              int iItem = (int)msg.Param1;
              int iAction = (int)message.Param1;
              if (iAction == (int)Action.ActionType.ACTION_SELECT_ITEM)
              {
                // play
                GUIListItem item = GUIControl.GetListItem(GetID, (int)Controls.List, iItem);
                g_Player.PlayAudioStream(item.Path);

                Parser parser = Parser.GetInstance();
                parser.SetParser(item.Path);

                //activate Recordings Screen
                GUIWindowManager.ActivateWindow(15634330);
              }
            }
            return true;
          }
        case GUIMessage.MessageType.GUI_MSG_WINDOW_DEINIT:
          {

          }
          break;
        case GUIMessage.MessageType.GUI_MSG_ITEM_FOCUS_CHANGED:
          {
            int iControl = message.SenderControlId;

            if (iControl == GUIRecordingsFacadeID)
            {
              GUIListItem item = GUIControl.GetSelectedListItem(GetID, GUIRecordingsFacadeID);
              if (item != null)
              {
                // GetSelectedListItem sets these two so not needed
                //GUIPropertyManager.SetProperty("#selecteditem", item.Label);
                //GUIPropertyManager.SetProperty("#selecteditem2", item.Label2);
              }
            }
            break;
          }
      }
      return base.OnMessage(message);

    }

    #endregion

    #region Private Methods

    public void LoadSettings()
    {
      using (MediaPortal.Profile.Settings xmlreader = new MediaPortal.Profile.Settings("MediaPortal.xml"))
      {
        RecDir = xmlreader.GetValueAsString("mystreamradio", "Record", Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Config) + "\\Record");
      }
    }

    void FillRecordings()
    {
      recDirectory.AddExtension(".mp3");
      recDirectory.ShowFilesWithoutExtension = false;

      foreach (GUIListItem item in recDirectory.GetDirectoryExt(RecDir))
      {
        if (!item.IsFolder)
        {
          
          item.Label = item.FileInfo.Name.ToString();
          try
          {
            //string[] field = item.Label.Split(' ');
            //string fname = field[1] + " " + field[2];
            //item.Label = item.FileInfo.CreationTime.Date.ToShortDateString() + "\n" + field[2];
          }
          catch
          {
            //item.Label = item.FileInfo.Name.ToString();
          }
          //GUIControl.AddListItemControl(GetID, (int)Controls.List, item);
          item.OnItemSelected += new MediaPortal.GUI.Library.GUIListItem.ItemSelectedHandler(item_OnItemSelected);
          facadeView.Add(item);
        }
      }

      string strObjects = String.Format("{0} {1}", GUIControl.GetItemCount(GetID, (int)Controls.List).ToString(), GUILocalizeStrings.Get(632));
      GUIPropertyManager.SetProperty("#itemcount", strObjects);

      SelectCurrentItem();

      if (selectedItemIndex >= 0)
        GUIControl.SelectItemControl(GetID, facadeView.GetID, selectedItemIndex);
    }

    GUIListItem GetSelectedItem()
    {
      return facadeView.SelectedListItem;
    }

    GUIListItem GetItem(int itemIndex)
    {
      if (itemIndex >= facadeView.Count || itemIndex < 0)
        return null;
      return facadeView[itemIndex];
    }

    int GetSelectedItemNo()
    {
      return facadeView.SelectedListItemIndex;
    }

    int GetItemCount()
    {
      return facadeView.Count;
    }

    void UpdateButtonStates()
    {
      int iControl = facadeView.GetID;
      GUIControl.FocusControl(GetID, iControl);

      string textLine = String.Empty;
      View view = (View)mapSettings.ViewAs;
      SortMethod method = (SortMethod)mapSettings.SortBy;
      bool sortAsc = mapSettings.SortAscending;

      switch (view)
      {
        case View.List:
          textLine = GUILocalizeStrings.Get(101);
          break;
        case View.Icons:
          textLine = GUILocalizeStrings.Get(100);
          break;
        case View.BigIcons:
          textLine = GUILocalizeStrings.Get(417);
          break;
        case View.Albums:
          textLine = GUILocalizeStrings.Get(417);
          break;
        case View.Filmstrip:
          textLine = GUILocalizeStrings.Get(733);
          break;
      }
      GUIControl.SetControlLabel(GetID, btnViewAs.GetID, textLine);

      switch (method)
      {
        case SortMethod.Name:
          textLine = GUILocalizeStrings.Get(103);
          break;
        case SortMethod.Date:
          textLine = GUILocalizeStrings.Get(104);
          break;
        case SortMethod.Size:
          textLine = GUILocalizeStrings.Get(105);
          break;
      }
      GUIControl.SetControlLabel(GetID, btnSortBy.GetID, textLine);
      btnSortBy.IsAscending = sortAsc;
    }

    void ShowThumbPanel()
    {
      int itemIndex = GetSelectedItemNo();
      if (mapSettings.ViewAs == (int)View.BigIcons)
      {
        facadeView.CurrentLayout = GUIFacadeControl.Layout.LargeIcons;
      }
      else if (mapSettings.ViewAs == (int)View.Albums)
      {
        facadeView.CurrentLayout = GUIFacadeControl.Layout.LargeIcons;
      }
      else if (mapSettings.ViewAs == (int)View.Icons)
      {
        facadeView.CurrentLayout = GUIFacadeControl.Layout.SmallIcons;
      }
      else if (mapSettings.ViewAs == (int)View.List)
      {
        facadeView.CurrentLayout = GUIFacadeControl.Layout.List;
      }
      else if (mapSettings.ViewAs == (int)View.Filmstrip)
      {
        facadeView.CurrentLayout = GUIFacadeControl.Layout.Filmstrip;
      }
      if (itemIndex > -1)
      {
        GUIControl.SelectItemControl(GetID, facadeView.GetID, itemIndex);
      }
      UpdateButtonStates();
    }

    private void SelectCurrentItem()
    {
      int iItem = facadeView.SelectedListItemIndex;
      if (iItem > -1)
      {
        GUIControl.SelectItemControl(GetID, facadeView.GetID, iItem);
      }
      UpdateButtonStates();
    }

    #endregion

    #region Sort Members
    void OnSort()
    {
      facadeView.Sort(this);
      SelectCurrentItem();
      UpdateButtonStates();
    }

    public int Compare(GUIListItem item1, GUIListItem item2)
    {
      if (item1 == item2)
        return 0;
      if (item1 == null)
        return -1;
      if (item2 == null)
        return -1;
      if (item1.IsFolder && item1.Label == "..")
        return -1;
      if (item2.IsFolder && item2.Label == "..")
        return -1;
      if (item1.IsFolder && !item2.IsFolder)
        return -1;
      else if (!item1.IsFolder && item2.IsFolder)
        return 1;

      string sizeItem1 = String.Empty;
      string sizeItem2 = String.Empty;
      if (item1.FileInfo != null && !item1.IsFolder)
        sizeItem1 = MediaPortal.Util.Utils.GetSize(item1.FileInfo.Length);
      if (item2.FileInfo != null && !item1.IsFolder)
        sizeItem2 = MediaPortal.Util.Utils.GetSize(item2.FileInfo.Length);

      SortMethod method = (SortMethod)mapSettings.SortBy;
      bool sortAsc = mapSettings.SortAscending;

      switch (method)
      {
        case SortMethod.Name:
          item1.Label2 = sizeItem1;
          item2.Label2 = sizeItem2;

          if (sortAsc)
          {
            return String.Compare(item1.Label, item2.Label, true);
          }
          else
          {
            return String.Compare(item2.Label, item1.Label, true);
          }


        case SortMethod.Date:
          if (item1.FileInfo == null)
            return -1;
          if (item2.FileInfo == null)
            return -1;

          item1.Label2 = item1.FileInfo.ModificationTime.ToShortDateString() + " " + item1.FileInfo.ModificationTime.ToString("t", CultureInfo.CurrentCulture.DateTimeFormat);
          item2.Label2 = item2.FileInfo.ModificationTime.ToShortDateString() + " " + item2.FileInfo.ModificationTime.ToString("t", CultureInfo.CurrentCulture.DateTimeFormat);
          if (sortAsc)
          {
            return DateTime.Compare(item1.FileInfo.ModificationTime, item2.FileInfo.ModificationTime);
          }
          else
          {
            return DateTime.Compare(item2.FileInfo.ModificationTime, item1.FileInfo.ModificationTime);
          }

        case SortMethod.Size:
          if (item1.FileInfo == null)
            return -1;
          if (item2.FileInfo == null)
            return -1;
          item1.Label2 = sizeItem1;
          item2.Label2 = sizeItem2;
          if (sortAsc)
          {
            return (int)(item1.FileInfo.Length - item2.FileInfo.Length);
          }
          else
          {
            return (int)(item2.FileInfo.Length - item1.FileInfo.Length);
          }
      }
      return 0;
    }
    #endregion

    private void item_OnItemSelected(GUIListItem item, GUIControl parent)
    {
      GUIFilmstripControl filmstrip = parent as GUIFilmstripControl;
      if (filmstrip == null)
        return;
      string thumbnailImage = item.ThumbnailImage;
      filmstrip.InfoImageFileName = thumbnailImage;
    }

    private void SortChanged(object sender, SortEventArgs e)
    {
      mapSettings.SortAscending = e.Order != System.Windows.Forms.SortOrder.Descending;
      OnSort();
      GUIControl.FocusControl(GetID, ((GUIControl)sender).GetID);
    }

  }
}