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
using System.Collections;
using System.Collections.Generic;
using System.Net;
using System.Globalization;
using System.Xml;
using System.Diagnostics;
using System.Drawing;
using System.Text.RegularExpressions;

using MediaPortal.Player;
using MediaPortal.GUI.Library;
using MediaPortal.Util;
using MediaPortal.Configuration;
using MediaPortal.Dialogs;
//using MediaPortal.Radio.Database;
using MediaPortal.Music.Database;

//using MediaPortal.Visualization;

//Bass classes
//using Un4seen.Bass;
//using Un4seen.Bass.Misc;

//using for token processing
using System.IO;
using System.Text;
using System.Linq;
using Action = MediaPortal.GUI.Library.Action;
using System.ComponentModel;



namespace MediaPortal.GUI.MyStreamRadio
{
  [PluginIcons("MyStreamRadio.StreamRadio.png", "MyStreamRadio.StreamRadioDisabled.png")]

  public class GUIRadio : GUIWindow, IComparer<GUIListItem>, ISetupForm, IShowPlugin
  {
    #region enums

    enum SortMethod
    {
      Name = 0,
      Type = 1,
      Genre = 2,
      Bitrate = 3,
      Number = 4,
      Language = 5
    }
    enum View : int
    {
      List = 0,
      Icons = 1,
      LargeIcons = 2,
    }

    #endregion

    #region Base variabeles

    View currentView = View.Icons;
    SortMethod currentSortMethod = SortMethod.Name;
    bool sortAscending = true;

    VirtualDirectory virtualDirectory = new VirtualDirectory();

    string currentFolder = string.Empty;

    string RootRadioFolder = string.Empty;
    string recordFolder = string.Empty;
    string currentFile = string.Empty;

    int selectedItemIndex = -1;

    GUIListItem currentItem;

    private string[] favorites;
    private string lastChannel;

    private static OnActionHandler ah = null;

    private string actualStation;
    private Parser parser;
    private string titleOld;
    private bool isInit;
    private string autoOn = string.Empty;

    // ticker for updates
    private System.Windows.Forms.Timer _Update = null;
    private System.Windows.Forms.Timer _Autostart = null;

    private const int GUIFacadeID = 50;

    private int displayMode = 1;
    private int displayTime = 1;
    private int actDisplayTime = 0;

    //private EncoderLAME lame;

    private bool useIcecast = false;
    private bool useShoutcast = false;

    private string engine = string.Empty;
    private int filter = 0;

    public List<AudioAddictAPI.AANetwork> networks = new List<AudioAddictAPI.AANetwork>();

    #endregion

    #region SkinControls

    [SkinControlAttribute(50)]
    protected GUIFacadeControl facadeView = null;
    [SkinControlAttribute(2)]
    protected GUIButtonControl btnViewAs = null;
    [SkinControlAttribute(3)]
    protected GUISortButtonControl btnSortBy = null;
    [SkinControlAttribute(6)]
    protected GUIButtonControl btnPrevious = null;
    [SkinControlAttribute(7)]
    protected GUIButtonControl btnNext = null;
    [SkinControlAttribute(9)]
    protected GUICheckButton btnRecord = null;
    [SkinControlAttribute(11)]
    protected GUIButtonControl btnRecordings = null;

    #endregion

    public GUIRadio()
    {
      GetID = (int)15634330;
      LoadSettings();
    }

    #region Serialisation

    void LoadSettings()
    {
      using (MediaPortal.Profile.Settings xmlreader = new MediaPortal.Profile.Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")))
      {
        #region path settings
        RootRadioFolder = xmlreader.GetValueAsString("mystreamradio", "Radiopath", Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Config) + "\\Radio");
        recordFolder = xmlreader.GetValueAsString("mystreamradio", "Record", Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Config) + "\\Record");

        Log.Debug("MyStreamRadio: radio folder = " + RootRadioFolder);
        Log.Debug("MyStreamRadio: record folder = " + recordFolder);

        if (!Directory.Exists(RootRadioFolder))
        {
          Log.Error("MyStreamRadio: radio path is not existing");
        }
        if (!Directory.Exists(recordFolder))
        {
          try { Directory.CreateDirectory(recordFolder); }
          catch
          {
            Log.Warn("MyStreamRadio: could not create record path");
          }
        }
        #endregion

        #region sort and view
        string tmpLine = string.Empty;
        tmpLine = (string)xmlreader.GetValue("mystreamradio", "viewby");
        if (tmpLine != null)
        {
          if (tmpLine == "list") currentView = View.List;
          else if (tmpLine == "icons") currentView = View.Icons;
          else if (tmpLine == "largeicons") currentView = View.LargeIcons;
        }

        tmpLine = (string)xmlreader.GetValue("mystreamradio", "sort");
        if (tmpLine != null)
        {
          if (tmpLine == "name") currentSortMethod = SortMethod.Name;
          else if (tmpLine == "type") currentSortMethod = SortMethod.Type;
          else if (tmpLine == "genre") currentSortMethod = SortMethod.Genre;
          else if (tmpLine == "bitrate") currentSortMethod = SortMethod.Bitrate;
          else if (tmpLine == "number") currentSortMethod = SortMethod.Number;
          else if (tmpLine == "language") currentSortMethod = SortMethod.Language;
        }
        sortAscending = xmlreader.GetValueAsBool("mystreamradio", "sortascending", true);
        #endregion

        lastChannel = (string)xmlreader.GetValue("mystreamradio", "lastchannel");
        autoOn = xmlreader.GetValueAsString("mystreamradio", "autoOn", "no");

        #region favorites
        favorites = new string[10];
        favorites[0] = (xmlreader.GetValueAsString("mystreamradio", "Fav01", "n.a."));
        favorites[1] = (xmlreader.GetValueAsString("mystreamradio", "Fav02", "n.a."));
        favorites[2] = (xmlreader.GetValueAsString("mystreamradio", "Fav03", "n.a."));
        favorites[3] = (xmlreader.GetValueAsString("mystreamradio", "Fav04", "n.a."));
        favorites[4] = (xmlreader.GetValueAsString("mystreamradio", "Fav05", "n.a."));
        favorites[5] = (xmlreader.GetValueAsString("mystreamradio", "Fav06", "n.a."));
        favorites[6] = (xmlreader.GetValueAsString("mystreamradio", "Fav07", "n.a."));
        favorites[7] = (xmlreader.GetValueAsString("mystreamradio", "Fav08", "n.a."));
        favorites[8] = (xmlreader.GetValueAsString("mystreamradio", "Fav09", "n.a."));
        favorites[9] = (xmlreader.GetValueAsString("mystreamradio", "Fav10", "n.a."));
        #endregion

        displayTime = xmlreader.GetValueAsInt("mystreamradio", "displayTime", 1);
        displayMode = xmlreader.GetValueAsInt("mystreamradio", "displayMode", 1);

        #region icecast / shoutcast
        useIcecast = xmlreader.GetValueAsBool("mystreamradio", "icecast", true);
        useShoutcast = xmlreader.GetValueAsBool("mystreamradio", "shoutcast", true);

        engine = xmlreader.GetValueAsString("audioplayer", "player", "");
        int selFilter = xmlreader.GetValueAsInt("mystreamradio", "kpsFilter", 0);

        switch (selFilter)
        {
          case 0:
            filter = 0;
            break;
          case 1:
            filter = 64;
            break;
          case 2:
            filter = 96;
            break;
          case 3:
            filter = 128;
            break;
          case 4:
            filter = 160;
            break;
          case 5:
            filter = 192;
            break;
          case 6:
            filter = 256;
            break;
          case 7:
            filter = 320;
            break;
        }
        #endregion
      }
    }
    void SaveSettings()
    {
      using (MediaPortal.Profile.Settings xmlwriter = new MediaPortal.Profile.Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")))
      {
        #region sort and view
        switch (currentView)
        {
          case View.List:
            xmlwriter.SetValue("mystreamradio", "viewby", "list");
            break;
          case View.Icons:
            xmlwriter.SetValue("mystreamradio", "viewby", "icons");
            break;
          case View.LargeIcons:
            xmlwriter.SetValue("mystreamradio", "viewby", "largeicons");
            break;
        }

        switch (currentSortMethod)
        {
          case SortMethod.Name:
            xmlwriter.SetValue("mystreamradio", "sort", "name");
            break;
          case SortMethod.Type:
            xmlwriter.SetValue("mystreamradio", "sort", "type");
            break;
          case SortMethod.Genre:
            xmlwriter.SetValue("mystreamradio", "sort", "genre");
            break;
          case SortMethod.Bitrate:
            xmlwriter.SetValue("mystreamradio", "sort", "bitrate");
            break;
          case SortMethod.Number:
            xmlwriter.SetValue("mystreamradio", "sort", "number");
            break;
          case SortMethod.Language:
            xmlwriter.SetValue("mystreamradio", "sort", "language");
            break;
        }
        xmlwriter.SetValueAsBool("mystreamradio", "sortascending", sortAscending);
        #endregion

        #region favorites
        if (favorites[0] != "n.a.") xmlwriter.SetValue("mystreamradio", "Fav01", favorites[0]);
        if (favorites[1] != "n.a.") xmlwriter.SetValue("mystreamradio", "Fav02", favorites[1]);
        if (favorites[2] != "n.a.") xmlwriter.SetValue("mystreamradio", "Fav03", favorites[2]);
        if (favorites[3] != "n.a.") xmlwriter.SetValue("mystreamradio", "Fav04", favorites[3]);
        if (favorites[4] != "n.a.") xmlwriter.SetValue("mystreamradio", "Fav05", favorites[4]);
        if (favorites[5] != "n.a.") xmlwriter.SetValue("mystreamradio", "Fav06", favorites[5]);
        if (favorites[6] != "n.a.") xmlwriter.SetValue("mystreamradio", "Fav07", favorites[6]);
        if (favorites[7] != "n.a.") xmlwriter.SetValue("mystreamradio", "Fav08", favorites[7]);
        if (favorites[8] != "n.a.") xmlwriter.SetValue("mystreamradio", "Fav09", favorites[8]);
        if (favorites[9] != "n.a.") xmlwriter.SetValue("mystreamradio", "Fav10", favorites[9]);
        #endregion
      }
    }

    #endregion

    #region BaseWindow Members

    public override bool Init()
    {
      ServicePointManager.DefaultConnectionLimit = 10;
      currentFolder = string.Empty;
      networks = AudioAddictAPI.GetNetworks();
      AudioAddictAPI.LoadInternalStations();

      return (Load(GUIGraphicsContext.Skin + @"\mystreamradio.xml"));
    }
    protected override void OnPageLoad()
    {
      if (ah == null)
      {
        ah = new OnActionHandler(OnAction2);
      }

      GUIGraphicsContext.OnNewAction -= ah;
      GUIGraphicsContext.OnNewAction += ah;

      g_Player.PlayBackStopped += new g_Player.StoppedHandler(g_Player_PlayBackStopped);

      LoadSettings();
      btnRecord.Selected = EncodeActive();

      #region set sort
      switch (currentSortMethod)
      {
        case SortMethod.Name:
          btnSortBy.SelectedItem = 0;
          break;
        case SortMethod.Type:
          btnSortBy.SelectedItem = 1;
          break;
        case SortMethod.Genre:
          btnSortBy.SelectedItem = 2;
          break;
        case SortMethod.Bitrate:
          btnSortBy.SelectedItem = 3;
          break;
        case SortMethod.Number:
          btnSortBy.SelectedItem = 4;
          break;
        case SortMethod.Language:
          btnSortBy.SelectedItem = 5;
          break;
      }
      #endregion

      virtualDirectory = new VirtualDirectory();
      Share share = new Share("default", RootRadioFolder);
      share.Default = true;
      virtualDirectory.Add(share);
      virtualDirectory.AddExtension(".xml");

      SelectCurrentItem();
      UpdateButtonStates();
      LoadDirectory();

      btnSortBy.SortChanged += new SortEventHandler(SortChanged);

      #region init timer
      if (_Update == null)
      {
        _Update = new System.Windows.Forms.Timer();
        _Update.Interval = 100;
        _Update.Enabled = false;
        _Update.Tick += new EventHandler(_Update_Tick);
      }
      #endregion

      #region autostart
      if (_Autostart == null)
      {
        _Autostart = new System.Windows.Forms.Timer();
        _Autostart.Interval = 1000;
        _Autostart.Tick += new EventHandler(_Autostart_Tick);
        _Autostart.Start();
      }
      else _Autostart.Start();
      #endregion

      //if (MediaPortal.Visualization.VisualizationBase.VisualizationWindow != null)
      //{
      //  if (MediaPortal.Visualization.VisualizationBase.VisualizationWindow.Controls["Display"] == null)
      //  {
      //    Log.Debug("Streamradio: Creating new label on Visualization screen");
      //    crtDisplay lb = new crtDisplay();
      //    lb.Name = "Display";
      //    lb.Visible = false;
      //    MediaPortal.Visualization.VisualizationBase.VisualizationWindow.Controls.Add(lb);
      //  }

      //  if (!isInit)
      //  {
      //    isInit = true;
      //    MediaPortal.Visualization.VisualizationBase.VisualizationWindow.SizeChanged += new EventHandler(VisualizationWindow_SizeChanged);
      //  }

      //}

      Log.Info("Streamradio: Player engine is " + engine);
      if (!engine.Contains("BASS"))
      {
        Log.Info("Streamradio: recording is disabled");
      }
      base.OnPageLoad();

    }
    protected override void OnPageDestroy(int newWindowId)
    {
      selectedItemIndex = facadeView.SelectedListItemIndex;
      SaveSettings();

      base.OnPageDestroy(newWindowId);
    }

    public override bool OnMessage(GUIMessage message)
    {
      switch (message.Message)
      {
        case GUIMessage.MessageType.GUI_MSG_WINDOW_INIT:
          {
            base.OnMessage(message);
            GUIPropertyManager.SetProperty("#currentmodule", "StreamRadio");
            return true;
          }
      }
      return base.OnMessage(message);

    }

    protected override void OnClicked(int controlId, GUIControl control, MediaPortal.GUI.Library.Action.ActionType actionType)
    {
      base.OnClicked(controlId, control, actionType);

      if (control == btnViewAs)
      {
        bool shouldContinue = false;
        do
        {
          shouldContinue = false;
          switch (currentView)
          {
            case View.List:
              currentView = View.Icons;
              //if (facadeView.ThumbnailView == null)
              //  shouldContinue = true;
              //else
                facadeView.CurrentLayout = GUIFacadeControl.Layout.SmallIcons;
              break;

            case View.Icons:
              currentView = View.LargeIcons;
              //if (facadeView.ThumbnailView == null)
              //  shouldContinue = true;
              //else
                facadeView.CurrentLayout = GUIFacadeControl.Layout.LargeIcons;
              break;

            case View.LargeIcons:
              currentView = View.List;
              //if (facadeView.ListView == null)
              //  shouldContinue = true;
              //else
                facadeView.CurrentLayout = GUIFacadeControl.Layout.List;
              break;
          }
        } while (shouldContinue);

        SelectCurrentItem();
        GUIControl.FocusControl(GetID, controlId);
        return;
      }//if (control == btnViewAs)

      if (control == btnSortBy)
      {
        OnShowSort();
      }

      if (control == btnRecord)
      {
        //OnRecord();
      }

      if (control == btnRecordings)
      {
        if (EncodeActive())
          btnRecord.Selected = false;

        g_Player.Stop();

        GUIWindowManager.ActivateWindow((int)15634331);
      }

      if (control == facadeView)
      {
        GUIMessage msg = new GUIMessage(GUIMessage.MessageType.GUI_MSG_ITEM_SELECTED, GetID, 0, controlId, 0, 0, null);
        OnMessage(msg);
        int itemIndex = (int)msg.Param1;
        if (actionType == Action.ActionType.ACTION_SELECT_ITEM)
        {
          OnClick(itemIndex);
        }
      }
    }

    private void UpdateButtonStates()
    {
      facadeView.IsVisible = false;
      facadeView.IsVisible = true;
      GUIControl.FocusControl(GetID, facadeView.GetID);

      string strLine = string.Empty;
      View view = currentView;
      switch (view)
      {
        case View.List:
          strLine = GUILocalizeStrings.Get(101);
          break;
        case View.Icons:
          strLine = GUILocalizeStrings.Get(100);
          break;
        case View.LargeIcons:
          strLine = GUILocalizeStrings.Get(417);
          break;
      }
      if (btnViewAs != null)
      {
        btnViewAs.Label = strLine;
      }

      switch (currentSortMethod)
      {
        case SortMethod.Name:
          strLine = GUILocalizeStrings.Get(103);
          break;
        case SortMethod.Type:
          strLine = GUILocalizeStrings.Get(668);
          break;
        case SortMethod.Genre:
          strLine = GUILocalizeStrings.Get(669);
          break;
        case SortMethod.Bitrate:
          strLine = GUILocalizeStrings.Get(670);
          break;
        case SortMethod.Number:
          strLine = GUILocalizeStrings.Get(620);
          break;
        case SortMethod.Language:
          strLine = GUILocalizeStrings.Get(304);
          break;
      }
      if (btnSortBy != null)
      {
        btnSortBy.Label = strLine;
        btnSortBy.IsAscending = sortAscending;
      }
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

    private void SwitchView()
    {
      switch (currentView)
      {
        case View.List:
          facadeView.CurrentLayout = GUIFacadeControl.Layout.List;
          break;
        case View.Icons:
          facadeView.CurrentLayout = GUIFacadeControl.Layout.SmallIcons;
          break;
        case View.LargeIcons:
          facadeView.CurrentLayout = GUIFacadeControl.Layout.LargeIcons;
          break;
      }

      UpdateButtonStates(); // Ensure "View: xxxx" button label is updated to suit
    }

    #endregion

    #region OnActions

    public override void OnAction(Action action)
    {
      #region prev/contex/parent
      if (action.wID == Action.ActionType.ACTION_PREVIOUS_MENU)
      {
        if (facadeView.Focus)
        {
          GUIListItem item = facadeView[0];
          if (item != null)
          {
            if (item.IsFolder && item.Label == "..")
            {
              currentFolder = item.Path;
              LoadDirectory();
              return;
            }
          }
        }
      }
      if (action.wID == Action.ActionType.ACTION_CONTEXT_MENU)
      {
        if (!g_Player.FullScreen)
        {
          OnContextMenu();
        }
      }
      if (action.wID == Action.ActionType.ACTION_PARENT_DIR)
      {
        GUIListItem item = facadeView[0];
        if (item != null)
        {
          if (item.IsFolder && item.Label == "..")
          {
            currentFolder = item.Path;
            LoadDirectory();
          }
        }
        return;
      }
      #endregion

      base.OnAction(action);
    }
    public void OnAction2(Action action)
    {
      if (action.wID == Action.ActionType.ACTION_RECORD)
      {
        //OnRecord();
      }

      if (action.wID == Action.ActionType.ACTION_STOP)
      {
        if (EncodeActive())
          btnRecord.Selected = false;
      }

      #region favorites is fullscreen
      if ((g_Player.FullScreen) && (StreamradioIsPlaying()))
      {
        if ((action.wID == Action.ActionType.REMOTE_1) ||
           ((action.wID == Action.ActionType.ACTION_KEY_PRESSED) && (action.m_key.KeyChar == 49)))
        {
          string[] s = favorites[0].Split('|');
          if (s.Length == 3) PlayDirect(favorites[0]);
        }
        if ((action.wID == Action.ActionType.REMOTE_2) ||
           ((action.wID == Action.ActionType.ACTION_KEY_PRESSED) && (action.m_key.KeyChar == 50)))
        {
          string[] s = favorites[1].Split('|');
          if (s.Length == 3) PlayDirect(favorites[1]);
        }
        if ((action.wID == Action.ActionType.REMOTE_3) ||
           ((action.wID == Action.ActionType.ACTION_KEY_PRESSED) && (action.m_key.KeyChar == 51)))
        {
          string[] s = favorites[2].Split('|');
          if (s.Length == 3) PlayDirect(favorites[2]);
        }
        if ((action.wID == Action.ActionType.REMOTE_4) ||
            ((action.wID == Action.ActionType.ACTION_KEY_PRESSED) && (action.m_key.KeyChar == 52)))
        {
          string[] s = favorites[3].Split('|');
          if (s.Length == 3) PlayDirect(favorites[3]);
        }
        if ((action.wID == Action.ActionType.REMOTE_5) ||
           ((action.wID == Action.ActionType.ACTION_KEY_PRESSED) && (action.m_key.KeyChar == 53)))
        {
          string[] s = favorites[4].Split('|');
          if (s.Length == 3) PlayDirect(favorites[4]);
        }
      }
      #endregion
    }

    #endregion

    #region Events & timers
    private void g_Player_PlayBackStopped(g_Player.MediaType type, int stoptime, string filename)
    {
      if (_Update.Enabled)
      {
        // start timer
        _Update.Enabled = false;
        _Update.Stop();

        //if (MediaPortal.Visualization.VisualizationBase.VisualizationWindow != null)
        //{
        //  crtDisplay mLabel = (crtDisplay)MediaPortal.Visualization.VisualizationBase.VisualizationWindow.Controls["Display"];
        //  if (mLabel != null) mLabel.Visible = false;
        //}

        GUIPropertyManager.SetProperty("#Play.Current.Title", "");
        GUIPropertyManager.SetProperty("#Play.Current.Artist", "");
        GUIPropertyManager.SetProperty("#Play.Current.Track", "");
      }

    }
    //private void VisualizationWindow_SizeChanged(object sender, EventArgs e)
    //{
    //  if (_Update.Enabled)
    //  {
    //    if (MediaPortal.Visualization.VisualizationBase.VisualizationWindow == null) return;

    //    crtDisplay mLabel = (crtDisplay)MediaPortal.Visualization.VisualizationBase.VisualizationWindow.Controls["Display"];
    //    if (mLabel == null) return;

    //    if (currentFile == g_Player.CurrentFile)
    //    {
    //      if (g_Player.FullScreen)
    //      {
    //        int x = MediaPortal.Visualization.VisualizationBase.VisualizationWindow.Width;
    //        int y = MediaPortal.Visualization.VisualizationBase.VisualizationWindow.Height;

    //        mLabel.Size = new Size(x, y / 8);
    //        mLabel.Location = new Point(0, y / 10 * 8);

    //        // set visible depending on mode
    //        if ((displayMode == 1) || ((displayMode == 2) && (actDisplayTime > 0)))
    //          mLabel.Visible = true;
    //      }
    //      else
    //      {
    //        mLabel.Visible = false;
    //      }
    //    }
    //    else
    //      mLabel.Visible = false;
    //  }
    //  else
    //  {
    //    // not enabled
    //  }
    //}

    private void _Update_Tick(Object obj, EventArgs e)
    {
      // running in 100ms
      if (actDisplayTime > 0) actDisplayTime--;

      if ((g_Player.Playing) && (_Update.Enabled))
      {
        if (currentFile == g_Player.CurrentFile)
        {
          crtDisplay mLabel = null;

          //if (MediaPortal.Visualization.VisualizationBase.VisualizationWindow != null)
          //{
          //  mLabel = (crtDisplay)MediaPortal.Visualization.VisualizationBase.VisualizationWindow.Controls["Display"];

          //  // set visible depending on mode
          //  if (mLabel != null)
          //  {
          //    if ((displayMode == 1) || ((displayMode == 2) && (actDisplayTime > 0)))
          //      mLabel.Visible = true;
          //    else
          //      mLabel.Visible = false;
          //  }
          //}

          if (parser != null)
          {
            if ((parser.Title != "") && (parser.Title != "...") && (parser.Title != null))
            {
              GUIPropertyManager.SetProperty("#Play.Current.Title", parser.Title.Trim());
              GUIPropertyManager.SetProperty("#Play.Current.Artist", parser.Artist.Trim());
              GUIPropertyManager.SetProperty("#Play.Current.Track", "Track 1");

              // new title ?
              if (parser.Title != titleOld)
              {
                actDisplayTime = displayTime * 10;

                titleOld = parser.Title;

                // do like lastfm
                // Send msg for Ballon Tip on song change
                GUIMessage msg = new GUIMessage(GUIMessage.MessageType.GUI_MSG_SHOW_BALLONTIP_SONGCHANGE, 0, 0, 0, 0, 0, null);
                msg.Label = parser.Title.Trim();
                msg.Label2 = parser.Artist.Trim();
                msg.Param1 = 5;
                GUIGraphicsContext.SendMessage(msg);
                msg = null;

                Log.Info("StreamRadio: Current track: {0} [{1}] - {2}", parser.Artist.Trim(), actualStation, parser.Title.Trim());
              }
            }
            //if (MediaPortal.Visualization.VisualizationBase.VisualizationWindow != null && mLabel != null)
            //{
            //  if (actualStation != null)
            //  {
            //    string[] now = actualStation.Split('|');
            //    if (now.Length != 3) return;

            //    string name = now[0];
            //    string url = now[1];
            //    string file = now[2];


            //    if (file.ToLower().Contains("xml"))
            //    {
            //      Station station = new Station(file);

            //      int _stream = (int)MediaPortal.Visualization.VisualizationBase.Bass.CurrentAudioStream;

            //      if (_stream != 0)
            //      {
            //        mLabel.Artist = parser.Artist;
            //        mLabel.Title = parser.Title;

            //        mLabel.Station = MediaPortal.Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Thumbs) + "\\Radio\\" + station.Logo;
            //        mLabel.Country = MediaPortal.Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Thumbs) + "\\Radio\\" + station.Country + ".png";
            //        mLabel.Desciption = station.Description;
            //        if (EncodeActive()) mLabel.Desciption = "RECORD";

            //        mLabel.BringToFront();
            //      }
            //    }
            //  }
            //}
          }
        }
      }
    }
    private void _Autostart_Tick(Object obj, EventArgs e)
    {
      _Autostart.Stop();

      if (autoOn == "yes")
      {
        if (g_Player.Playing == false)
        {
          string[] now = lastChannel.Split('|');
          if (now.Length == 3)
          {
            Log.Info("Streamradio: Autostart playing last station.");
            PlayDirect(lastChannel);
          }
        }
      }

      _Autostart = null;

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
      if (item1 == item2) return 0;
      if (item1 == null) return -1;
      if (item2 == null) return -1;
      if (item1.IsFolder && item1.Label == "..") return -1;
      if (item2.IsFolder && item2.Label == "..") return -1;
      if (item1.IsFolder && !item2.IsFolder) return -1;
      else if (!item1.IsFolder && item2.IsFolder) return 1;


      SortMethod method = currentSortMethod;
      bool bAscending = sortAscending;
      RadioStation station1 = item1.MusicTag as RadioStation;
      RadioStation station2 = item2.MusicTag as RadioStation;
      switch (method)
      {
        case SortMethod.Name:
          if (bAscending)
          {
            return String.Compare(item1.Label, item2.Label, true);
          }
          else
          {
            return String.Compare(item2.Label, item1.Label, true);
          }

        case SortMethod.Type:
          string strURL1 = string.Empty;
          string strURL2 = string.Empty;
          if (station1 != null) strURL1 = station1.URL;
          else
          {
            if (item1.IconImage.ToLower().Equals("defaultmyradiostream.png"))
              strURL1 = "1";
          }

          if (station2 != null) strURL2 = station2.URL;
          else
          {
            if (item2.IconImage.ToLower().Equals("defaultmyradiostream.png"))
              strURL2 = "1";
          }

          if (strURL1.Equals(strURL2))
          {
            if (bAscending)
            {
              return String.Compare(item1.Label, item2.Label, true);
            }
            else
            {
              return String.Compare(item2.Label, item1.Label, true);
            }
          }
          if (bAscending)
          {
            if (strURL1.Length > 0) return 1;
            else return -1;
          }
          else
          {
            if (strURL1.Length > 0) return -1;
            else return 1;
          }
        //break;

        case SortMethod.Genre:
          if (station1 != null && station2 != null)
          {
            if (station1.Genre.Equals(station2.Genre))
              goto case SortMethod.Bitrate;
            if (bAscending)
            {
              return String.Compare(station1.Genre, station2.Genre, true);
            }
            else
            {
              return String.Compare(station2.Genre, station1.Genre, true);
            }
          }
          else
          {
            return 0;
          }
        //break;

        case SortMethod.Number:
          if (station1 != null && station2 != null)
          {
            if (bAscending)
            {
              if (station1.Sort > station2.Sort) return 1;
              else return -1;
            }
            else
            {
              if (station2.Sort > station1.Sort) return 1;
              else return -1;
            }
          }

          if (station1 != null) return -1;
          if (station2 != null) return 1;
          return 0;
        //break;

        case SortMethod.Bitrate:
          if (station1 != null && station2 != null)
          {
            if (bAscending)
            {
              if (station1.BitRate > station2.BitRate) return 1;
              else return -1;
            }
            else
            {
              if (station2.BitRate > station1.BitRate) return 1;
              else return -1;
            }
          }
          return 0;

        case SortMethod.Language:
          if (station1 != null && station2 != null)
          {
            if (bAscending)
            {
              return String.Compare(station1.Language, station2.Language, true);
            }
            else
            {
              return String.Compare(station2.Language, station1.Language, true);
            }
          }
          else
          {
            return 0;
          }
        //break;
      }
      return 0;
    }
    #endregion

    private void OnClick(int itemIndex)
    {
      GUIListItem item = facadeView.SelectedListItem;

      if (item == null) return;
      if (item.IsFolder)
      {
        selectedItemIndex = -1;

        currentFolder = item.Path;
        LoadDirectory();
      }
      else
      {
        Play(item);
      }
    }

    private void LoadDirectory()
    {

        BackgroundWorker ListAdder = new BackgroundWorker();
        ListAdder.DoWork += new DoWorkEventHandler(ListAdder_DoWork);
        ListAdder.RunWorkerAsync();
    }

    private void ListAdder_DoWork(object sender, DoWorkEventArgs e)
    {
        LoadDirectoryAsync();
    }

    private void LoadDirectoryAsync()
    {
      GUIWaitCursor.Show();
      GUIControl.ClearControl(GetID, facadeView.GetID);

      string objectCount = String.Empty;
      int totalItems = 0;

      GUIListItem aItem = null;

      if (RootRadioFolder.Length != 0)
      {
          #region special folder
          string folderName = currentFolder;

          if (folderName.Length == 0) folderName = RootRadioFolder;

          // icecast folder
          if (folderName == RootRadioFolder)
          {
              #region add AudioAddict networks
              foreach (AudioAddictAPI.AANetwork net in networks)
              {
                  GUIListItem aaItem = new GUIListItem();
                  aaItem.Label = net.name;
                  aaItem.Path = net.name;
                  aaItem.IsFolder = true;
                  aaItem.MusicTag = net;
                  Util.Utils.SetDefaultIcons(aaItem);
                  facadeView.Add(aaItem);
                  totalItems++;
                  aaItem.Dispose();
              }
              #endregion

              if (useIcecast)
              {
                  aItem = new GUIListItem();
                  aItem.Label = "Icecast";
                  aItem.Path = "Icecast";
                  aItem.IsFolder = true;
                  aItem.MusicTag = null;
                  aItem.IconImageBig = "icecastBig.png";
                  aItem.IconImage = "icecast.png";

                  facadeView.Add(aItem);
                  totalItems++;
              }
              if (useShoutcast)
              {
                  aItem = new GUIListItem();
                  aItem.Label = "Shoutcast";
                  aItem.Path = "Shoutcast";
                  aItem.IsFolder = true;
                  aItem.MusicTag = null;
                  aItem.IconImageBig = "shoutBig.png";
                  aItem.IconImage = "shout.png";

                  facadeView.Add(aItem);
                  totalItems++;
              }
          }
          #endregion

          if (folderName.Contains(RootRadioFolder))
          {

              #region fill normal folder
              List<GUIListItem> items = new List<GUIListItem>();
              items = virtualDirectory.GetDirectoryExt(folderName);

              Log.Debug("Streamradio: loading directory with " + items.Count + " items");

              foreach (GUIListItem item in items)
              {
                  int i = 0;
                  if (!item.IsFolder)
                  {
                      item.MusicTag = null;

                      item.IconImageBig = "DefaultMyradioStreamBig.png";
                      item.IconImage = "DefaultMyradioStream.png";

                      if (item.Path.Contains("xml"))
                      {
                          RadioStation radio = new RadioStation();

                          try
                          {
                              XmlDocument doc = new XmlDocument();
                              doc.Load(item.Path);

                              string path = Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Config);
                              path += "\\Thumbs\\Radio\\";

                              string img = path + doc.SelectSingleNode("/profile/station/logo").InnerText;

                              item.IconImageBig = img;
                              item.IconImage = img;
                              item.ThumbnailImage = img;

                              radio.URL = doc.SelectSingleNode("/profile/stream/url").InnerText;
                              radio.Name = doc.SelectSingleNode("/profile/station/name").InnerText.ToLower();
                              radio.Sort = i;

                              radio.Genre = doc.SelectSingleNode("/profile/station/category").InnerText.ToLower();
                              radio.Language = doc.SelectSingleNode("/profile/station/language").InnerText.ToLower();

                              item.MusicTag = radio;

                              // make  sure to use the name from the xml
                              item.Label = doc.SelectSingleNode("/profile/station/name").InnerText;

                              facadeView.Add(item);
                              totalItems++;
                              i++;
                          }
                          catch (Exception ex)
                          {
                              Log.Error("Streamradio: Error reading xml " + item.Path);
                              Log.Error("Streamradio: Reason : " + ex.Message);
                          }
                      }

                  }
                  else
                  {
                      // add folder
                      if (item.Label.Equals(".."))
                      { // not on top folder
                          if (folderName == RootRadioFolder) continue;
                      }
                      facadeView.Add(item);
                      totalItems++;
                  }

              }
              #endregion
          }
          else
          {

              if (networks.Select(n => n.name).Contains(folderName))
              {
                  aItem = new GUIListItem();
                  aItem.Label = "..";
                  aItem.Path = RootRadioFolder;

                  aItem.IsFolder = true;
                  aItem.MusicTag = null;
                  aItem.IconImageBig = "defaultFolderBackBig.png";
                  aItem.IconImage = "defaultFolderBack.png";

                  facadeView.Add(aItem);
                  totalItems++;

                  List<AudioAddictAPI.AAChannel> aaChannels = AudioAddictAPI.GetChannels(folderName);
                  foreach (AudioAddictAPI.AAChannel aaCh in aaChannels)
                  {
                      AudioAddictAPI.AANetwork network = networks.First(n => n.name == folderName);
                      AudioAddictAPI.RadioNetwork nw = new AudioAddictAPI.RadioNetwork { ListenURL = network.listen_url, Key = network.key, Name = network.name };
                      AudioAddictAPI.AAChannelInfo ai = AudioAddictAPI.GetChannelInfo(aaCh, nw);
                      GUIListItem aaItem = new GUIListItem();
                      aaItem.Label = aaCh.name;
                      aaItem.MusicTag = aaCh;
                      aaItem.IconImageBig = ai.LocalImage;
                      aaItem.IconImage = ai.LocalImage;
                      facadeView.Add(aaItem);
                      totalItems++;
                      //aaItem.Dispose();

                  }


              }

              if (folderName == "Shoutcast")
              {
                  #region shoutcast genre
                  aItem = new GUIListItem();
                  aItem.Label = "..";
                  aItem.Path = RootRadioFolder;

                  aItem.IsFolder = true;
                  aItem.MusicTag = null;
                  aItem.IconImageBig = "defaultFolderBackBig.png";
                  aItem.IconImage = "defaultFolderBack.png";

                  facadeView.Add(aItem);
                  totalItems++;

                  try
                  {
                      XmlDocument doc = new XmlDocument();
                      doc.Load("http://yp.shoutcast.com/sbin/newxml.phtml");
                      XmlNodeList list = doc.GetElementsByTagName("genre");

                      for (int i = 0; i < list.Count; i++)
                      {
                          string s = list[i].Attributes[0].Value;

                          aItem = new GUIListItem();
                          aItem.Label = s;
                          aItem.Path = "Shoutcast/" + s;
                          aItem.IsFolder = true;

                          aItem.MusicTag = null;
                          aItem.IconImageBig = "defaultFolderBig.png";
                          aItem.IconImage = "defaultFolder.png";

                          facadeView.Add(aItem);
                          totalItems++;

                      }
                  }
                  catch
                  {

                  }
                  #endregion
              }
              if ((folderName != "Shoutcast") && folderName.Contains("Shoutcast"))
              {
                  #region shoutcast channels
                  if (folderName.Length > 10)
                  {
                      aItem = new GUIListItem();
                      aItem.Label = "..";
                      aItem.Path = "Shoutcast";

                      aItem.IsFolder = true;
                      aItem.MusicTag = null;
                      aItem.IconImageBig = "defaultFolderBackBig.png";
                      aItem.IconImage = "defaultFolderBack.png";

                      facadeView.Add(aItem);
                      totalItems++;

                      string section = folderName.Substring(10, folderName.Length - 10);

                      try
                      {
                          XmlDocument doc = new XmlDocument();
                          doc.Load("http://yp.shoutcast.com/sbin/newxml.phtml?genre=" + section);
                          XmlNodeList list = doc.GetElementsByTagName("station");

                          for (int i = 0; i < list.Count; i++)
                          {
                              string name = list[i].Attributes["name"].Value.ToString();
                              string mt = list[i].Attributes["mt"].Value.ToString();
                              string id = list[i].Attributes["id"].Value.ToString();
                              string br = list[i].Attributes["br"].Value.ToString();
                              string genre = list[i].Attributes["genre"].Value.ToString();

                              // get bitrate
                              int bitrate = 0;
                              try
                              {
                                  bitrate = Convert.ToInt32(br);
                              }
                              catch { }

                              if (bitrate >= filter)
                              {
                                  aItem = new GUIListItem();

                                  aItem.Label = name;
                                  aItem.Path = "http://yp.shoutcast.com/sbin/tunein-station.pls?id=" + id;
                                  aItem.IsFolder = false;

                                  RadioStation radio = new RadioStation();
                                  radio.BitRate = bitrate;
                                  radio.Genre = genre;
                                  radio.ID = Convert.ToInt32(id);
                                  radio.Name = name;
                                  radio.URL = aItem.Path;
                                  radio.Sort = i;

                                  aItem.MusicTag = radio;
                                  aItem.IconImageBig = "DefaultMyradioStreamBig.png";
                                  aItem.IconImage = "DefaultMyradioStream.png";

                                  facadeView.Add(aItem);
                                  totalItems++;
                              }
                          }
                      }
                      catch
                      {
                          // doc not loaded ?
                      }
                  }
                  #endregion
              }
              if (folderName.Contains("Icecast"))
              {
                  #region icecast channels

                  aItem = new GUIListItem();
                  aItem.Label = "..";
                  aItem.Path = RootRadioFolder;

                  aItem.IsFolder = true;
                  aItem.MusicTag = null;
                  aItem.IconImageBig = "defaultFolderBackBig.png";
                  aItem.IconImage = "defaultFolderBack.png";

                  facadeView.Add(aItem);
                  totalItems++;

                  try
                  {
                      XmlDocument doc = new XmlDocument();
                      doc.Load("http://dir.xiph.org/yp.xml");
                      XmlNodeList list = doc.GetElementsByTagName("entry");

                      for (int i = 0; i < list.Count; i++)
                      {
                          string name = string.Empty;
                          string br = string.Empty;
                          string url = string.Empty;
                          string genre = string.Empty;

                          XmlNode node = list[i];
                          foreach (XmlNode child in node)
                          {
                              if (child.Name == "server_name") name = child.InnerText;
                              if (child.Name == "bitrate") br = child.InnerText;
                              if (child.Name == "genre") genre = child.InnerText;
                              if (child.Name == "listen_url") url = child.InnerText;
                          }

                          // get bitrate
                          int bitrate = 0;
                          try
                          {
                              bitrate = Convert.ToInt32(br);
                          }
                          catch { }

                          if (bitrate >= filter)
                          {
                              aItem = new GUIListItem();

                              aItem.Label = name;
                              aItem.Path = url;
                              aItem.IsFolder = false;

                              RadioStation radio = new RadioStation();

                              radio.BitRate = bitrate;
                              radio.Genre = genre;
                              radio.ID = i;
                              radio.Name = name;
                              radio.URL = aItem.Path;
                              radio.Sort = i;

                              aItem.MusicTag = radio;
                              aItem.IconImageBig = "DefaultMyradioStreamBig.png";
                              aItem.IconImage = "DefaultMyradioStream.png";

                              facadeView.Add(aItem);
                              totalItems++;
                          }
                      }
                  }
                  catch
                  {
                      // doc not loaded ?
                  }
              }
                  #endregion
          }
      }

      SwitchView();
      OnSort();

      //set object count label
      GUIPropertyManager.SetProperty("#itemcount", MediaPortal.Util.Utils.GetObjectCountLabel(totalItems));

      SelectCurrentItem();

      //set selected item
      if (selectedItemIndex >= 0)
        GUIControl.SelectItemControl(GetID, facadeView.GetID, selectedItemIndex);

      GUIWaitCursor.Hide();
    }

    private void OnShowSort()
    {
      GUIDialogMenu dlg = (GUIDialogMenu)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_MENU);
      if (dlg == null) return;
      dlg.Reset();
      dlg.SetHeading(495); // Sort options

      dlg.AddLocalizedString(103); // name
      dlg.AddLocalizedString(668); // Type
      dlg.AddLocalizedString(669); // genre
      dlg.AddLocalizedString(670); // bitrate
      dlg.AddLocalizedString(620); // number
      dlg.AddLocalizedString(304); // language

      dlg.SelectedLabel = (int)currentSortMethod;

      // show dialog and wait for result
      dlg.DoModal(GetID);
      if (dlg.SelectedId == -1) return;

      switch (dlg.SelectedId)
      {
        case 103:
          currentSortMethod = SortMethod.Name;
          break;
        case 668:
          currentSortMethod = SortMethod.Type;
          break;
        case 669:
          currentSortMethod = SortMethod.Genre;
          break;
        case 670:
          currentSortMethod = SortMethod.Bitrate;
          break;
        case 620:
          currentSortMethod = SortMethod.Number;
          break;
        case 304:
          currentSortMethod = SortMethod.Language;
          break;
        default:
          currentSortMethod = SortMethod.Name;
          break;
      }

      OnSort();
      if (btnSortBy != null)
        GUIControl.FocusControl(GetID, btnSortBy.GetID);
    }

    private void OnContextMenu()
    {
      if (facadeView.SelectedListItem == null) return;
      GUIDialogMenu dlg = (GUIDialogMenu)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_MENU);

      #region show menu
      dlg.Reset();

      dlg.SetHeading(GUILocalizeStrings.Get(932));

      dlg.Add(GUILocalizeStrings.Get(930));
      for (int i = 0; i < 10; i++)
      {
        string[] s = favorites[i].Split('|');
        if (s.Length == 3)
        {
          dlg.Add(s[0]);
        }
        else
        {
          dlg.Add("n.a.");
        }
      }

      dlg.DoModal(GetID);
      #endregion

      #region play favorites
      if (dlg.SelectedLabel >= 1)
      {
        string sel = string.Empty;

        for (int i = 0; i < 10; i++)
        {
          string[] s = favorites[i].Split('|');
          if (dlg.SelectedLabelText == s[0])
          {
            sel = favorites[i];
          }
        }

        string[] now = sel.Split('|');
        if (now.Length == 3)
        {
          PlayDirect(sel);
        }
      }
      #endregion

      #region add favorites
      if (dlg.SelectedLabel == 0)
      {
        GUIListItem item = facadeView.SelectedListItem;
        RadioStation radio = (RadioStation)item.MusicTag;

        if (!item.IsFolder)
        {
          favorites[9] = favorites[8];
          favorites[8] = favorites[7];
          favorites[7] = favorites[6];
          favorites[6] = favorites[5];
          favorites[5] = favorites[4];
          favorites[4] = favorites[3];
          favorites[3] = favorites[2];
          favorites[2] = favorites[1];
          favorites[1] = favorites[0];

          favorites[0] = item.Label + "|" + radio.URL + "|" + item.Path;
        }
      }
      #endregion
    }

    //private void OnRecord()
    //{
    //  if (StreamradioIsPlaying())
    //  {
    //    if (!engine.Contains("BASS"))
    //    {
    //      GUIDialogOK dlg = (GUIDialogOK)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_OK);
    //      dlg.SetHeading("BASS engine is not active !");
    //      dlg.SetLine(1, "Recording is not possible !");
    //      dlg.SetLine(2, "Activate BASS engine under Music /");
    //      dlg.SetLine(3, "Player Settings.");
    //      dlg.DoModal(GUIWindowManager.ActiveWindow);
    //    }
    //    else
    //    {
    //      if ((g_Player.Playing) && (!g_Player.CurrentFile.StartsWith(Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Config))))
    //      {
    //        int _stream = (int)MediaPortal.Visualization.VisualizationBase.Bass.CurrentAudioStream;

    //        if (_stream != 0)
    //        {
    //          if (!EncodeActive())
    //          {
    //            Log.Debug("MyStreamRadio | start recording");

    //            #region build file name
    //            string[] now = actualStation.Split('|');
    //            if (now.Length != 3) return;

    //            string fName = now[0];
    //            string url = now[1];
    //            string file = now[2];

    //            Regex regex = new Regex(@"[\\/:*?<>|\b]");
    //            fName = regex.Replace(fName, "_");
    //            fName = fName.Replace(' ', '_');
    //            fName = fName.Replace('.', '_');
    //            fName = fName.Replace('!', '_');
    //            fName = fName.Replace('"', '_');
    //            fName = fName.Replace('\'', '_');
    //            fName = fName.Replace('*', '_');

    //            if (!recordFolder.EndsWith("\\"))
    //              recordFolder = recordFolder + "\\";

    //            string name = fName + "_";

    //            name += DateTime.Now.Year.ToString() + "_";
    //            name += string.Format("{0:00}", DateTime.Now.Month) + "_";
    //            name += string.Format("{0:00}", DateTime.Now.Day) + "_";

    //            name += string.Format("{0:00}", DateTime.Now.Hour);
    //            name += string.Format("{0:00}", DateTime.Now.Minute);

    //            name = name.Replace('.', '_');
    //            name = name.Replace(':', '_');

    //            #endregion

    //            string recordFile = recordFolder + name + ".mp3";
    //            Log.Debug("MyStreamRadio | record file : " + recordFile);

    //            lame = new EncoderLAME(_stream);
    //            lame.InputFile = null;
    //            lame.OutputFile = recordFile;
    //            lame.LAME_Bitrate = (int)EncoderLAME.BITRATE.kbps_192;
    //            lame.LAME_Mode = EncoderLAME.LAMEMode.Default;
    //            lame.LAME_TargetSampleRate = (int)EncoderLAME.SAMPLERATE.Hz_44100;
    //            lame.LAME_Quality = EncoderLAME.LAMEQuality.Quality;

    //            bool result = lame.Start(null, IntPtr.Zero, false);

    //            if (result == true)
    //            {
    //              Log.Debug("MyStreamRadio | recording works");
    //            }
    //            else
    //            {
    //              Log.Debug("MyStreamRadio | recording did NOT work");
    //              lame.Stop();
    //            }
    //          }
    //          else
    //          {
    //            Log.Debug("MyStreamRadio | stop recording");
    //            lame.Stop();
    //          }
    //        }
    //        else
    //        {
    //          Log.Debug("MyStreamRadio | no stream found !");
    //          // no stream
    //        }
    //      }
    //    }
    //  }
    //  btnRecord.Selected = EncodeActive();
    //}

    private void Play(GUIListItem item)
    {
      RadioStation station = item.MusicTag as RadioStation;
      currentItem = item;

      // We have the Station Name in there to retrieve the correct Coverart for the station in the Vis Window
      GUIPropertyManager.RemovePlayerProperties();
      GUIPropertyManager.SetProperty("#Play.Current.ArtistThumb", station.Name);
      GUIPropertyManager.SetProperty("#Play.Current.Album", station.Name);

      actualStation = station.Name + "|" + station.URL + "|" + item.Path;
      using (MediaPortal.Profile.Settings xmlwriter = new MediaPortal.Profile.Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")))
      {
        xmlwriter.SetValue("mystreamradio", "lastchannel", actualStation);
      }

      if (station.URL.Contains("token"))
      {
        string newToken = GetToken(station.URL);
        if (newToken != "")
        {
          station.URL = newToken;
        }
        else
        {
          GUIDialogText dlg = (GUIDialogText)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_TEXT);
          dlg.SetHeading("Error getting token"); // help dialog heading
          dlg.SetText("Could not receive the token"); // help dialog text
          dlg.DoModal(GetID);
        }
      }

      bool playResult = g_Player.PlayAudioStream(station.URL);
      if (!g_Player.Playing)
      {
        GUIDialogText dlg = (GUIDialogText)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_TEXT);
        dlg.SetHeading("Error start playing"); // help dialog heading
        dlg.SetText("Could not play the stream\n" + item.Path); // help dialog text
        dlg.DoModal(GetID);
      }
      else
      {
        // start timer
        _Update.Enabled = true;
        _Update.Start();

        currentFile = g_Player.CurrentFile;

        parser = Parser.GetInstance();
        parser.SetParser(item.Path);
      }
    }

    private void PlayDirect(string Data)
    {
      Debug.WriteLine("PlayDirect " + Data);

      string[] now = Data.Split('|');
      if (now.Length != 3) return;

      string name = now[0];
      string url = now[1];
      string file = now[2];

      actualStation = name + "|" + url + "|" + file;

      g_Player.Stop();

      if (url == null) return;

      if (url.Contains("token")) url = GetToken(url);
      bool playResult = g_Player.PlayAudioStream(url);

      // We have the Station Name in there to retrieve the correct Coverart for the station in the Vis Window
      GUIPropertyManager.RemovePlayerProperties();
      GUIPropertyManager.SetProperty("#Play.Current.ArtistThumb", name);
      GUIPropertyManager.SetProperty("#Play.Current.Album", name);

      if (!g_Player.Playing)
      {
        GUIDialogText dlg = (GUIDialogText)GUIWindowManager.GetWindow((int)GUIWindow.Window.WINDOW_DIALOG_TEXT);
        dlg.SetHeading("Error start playing"); // help dialog heading
        dlg.SetText("Could not play the stream\n" + url); // help dialog text
        dlg.DoModal(GetID);
      }
      else
      {
        Parser parser = Parser.GetInstance();
        parser.SetParser(file);
      }
    }

    private string GetToken(string url)
    {
      string s = "";

      try
      {
        string str = "";

        // get stream parameter
        string[] parts = url.Split('&');
        for (int i = 0; i < parts.Length; i++)
        {
          if (parts[i].Contains("stream"))
          {
            int x = parts[i].IndexOf("=");
            str = parts[i].Substring(x + 1, parts[i].Length - 1 - x);
            break;
          }
        }

        //url = @"http://213.200.64.229/sltokens/stream-radio-player.php?stream=" + str;
        url = @"http://edge.download.newmedia.nacamar.net/sltokens/stream-radio-player.php?stream=" + str;
        Uri uri = new Uri(url);
        WebRequest request = WebRequest.Create(uri);
        request.Credentials = new NetworkCredential("", "");
        request.Timeout = 5000;

        WebResponse response = request.GetResponse();
        Stream receiveStream = response.GetResponseStream();
        Encoding encode = System.Text.Encoding.GetEncoding("iso-8859-1");

        StreamReader xr = new StreamReader(receiveStream);

        while (!xr.EndOfStream)
        {
          s = xr.ReadLine();
          if (s.Contains("var token"))
          {
            int x = s.IndexOf("\"");
            int y = s.IndexOf("\"", x + 1);
            s = s.Substring(x + 1, y - x - 1);

            // get stream parameter
            for (int i = 0; i < parts.Length; i++)
            {
              if (parts[i].Contains("token"))
              {
                parts[i] = "token=" + s;
              }
            }

            s = "";
            for (int i = 0; i < parts.Length; i++)
            {
              s += parts[i];
              if (i != parts.Length - 1) s += "&";
            }

            Debug.WriteLine("Streamradio: new token found: " + s);
            Log.Info("Streamradio: new token found: " + s);
            return s;
          }
        }
      }
      catch
      {
      }

      Log.Error("Streamradio: no token found");

      return s;
    }

    void SortChanged(object sender, SortEventArgs e)
    {
      sortAscending = e.Order != System.Windows.Forms.SortOrder.Descending;

      OnSort();

      GUIControl.FocusControl(GetID, ((GUIControl)sender).GetID);
    }

    #region ISetupForm Members

    public bool CanEnable()
    {
      return true;
    }

    public string PluginName()
    {
      return "StreamRadio";
    }

    public bool HasSetup()
    {
      return true;
    }
    public bool DefaultEnabled()
    {
      return true;
    }

    public int GetWindowId()
    {
      return GetID;
    }

    public bool GetHome(out string strButtonText, out string strButtonImage, out string strButtonImageFocus, out string strPictureImage)
    {
      string name = "Streamradio";
      using (MediaPortal.Profile.Settings xmlreader = new MediaPortal.Profile.Settings("MediaPortal.xml"))
      {
        name = xmlreader.GetValueAsString("mystreamradio", "pluginName", "My StreamRadio");
      }
      strButtonText = name;

      strButtonImage = String.Empty;
      strButtonImageFocus = String.Empty;
      strPictureImage = "hover_my StreamRadio";
      return true;

    }

    public string Author()
    {
      return "Frodo / Mark Koenig (kroko) 2009";
    }

    public string Description()
    {
      return "Listen to internet radio or Shoutcast streams";
    }

    public void ShowPlugin()
    {
      System.Windows.Forms.Form setup = new frmSetup();
      setup.ShowDialog();
    }

    #endregion

    #region IShowPlugin Members

    public bool ShowDefaultHome()
    {
      return true;
    }

    #endregion

    #region some helper methods

    private bool IsUrl(string fileName)
    {
      if (fileName.ToLower().StartsWith("http:") || fileName.ToLower().StartsWith("https:") ||
      fileName.ToLower().StartsWith("mms:") || fileName.ToLower().StartsWith("rtsp:"))
      {
        return true;
      }
      return false;
    }
    private bool EncodeActive()
    {
      //try
      //{
      //  if (MediaPortal.Visualization.VisualizationBase.Bass.Initialized)
      //  {
      //    int _stream = (int)MediaPortal.Visualization.VisualizationBase.Bass.CurrentAudioStream;
      //    if (_stream != 0)
      //    {
      //      if (lame == null) return false;
      //      if (lame.IsActive) return true;
      //    }
      //  }
      //}
      //catch (Exception e)
      //{
      //  Log.Error("Error getting current BASS Audio Stream." + "\n" + e.Message);
      //}

      return false;
    }
    private bool StreamradioIsPlaying()
    {
      if (currentFile == g_Player.CurrentFile) return true;
      return false;
    }

    #endregion

  }
}