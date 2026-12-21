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
using System.IO;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using MediaPortal.Configuration;

namespace MediaPortal.GUI.MyStreamRadio
{
  public partial class frmSetup : Form
  {
    #region variable declaration
    private string lastChannel = "nothing";
    private string lastFile = string.Empty;
    private XmlDocument doc;
    private class Data
    {
      public string Name;
      public string Link;
    }
    #endregion

    public frmSetup()
    {
      InitializeComponent();

      doc = new XmlDocument();
      doc.Load(new StreamReader(GetEmbeddedResourceStream("MyStreamRadio.Template.xml"), Encoding.UTF8));
    }
    private void frmSetup_Load(object sender, EventArgs e)
    {
      cmbFilter.SelectedIndex = 0;
      LoadSettings();
    }

    private void btnRadio_Click(object sender, EventArgs e)
    {
      try
      {
        FolderBrowserDialog dialog = new FolderBrowserDialog();
        dialog.SelectedPath = edtRadio.Text;

        if (dialog.ShowDialog() == DialogResult.OK)
        {
          edtRadio.Text = dialog.SelectedPath;
        }
      }
      catch (Exception)
      {
      }
    }
    private void btnSelSave_Click(object sender, EventArgs e)
    {
      try
      {
        FolderBrowserDialog dialog = new FolderBrowserDialog();
        dialog.SelectedPath = edtRecord.Text;

        if (dialog.ShowDialog() == DialogResult.OK)
        {
          edtRecord.Text = dialog.SelectedPath;
        }
      }
      catch (Exception)
      {
      }
    }

    private void btnCancel_Click(object sender, EventArgs e)
    {
      this.Close();
    }
    private void btnSave_Click(object sender, EventArgs e)
    {
      SaveSettings();
      this.Close();
    }

    void LoadSettings()
    {
        using (MediaPortal.Profile.Settings xmlreader = new MediaPortal.Profile.Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")))
      {
        edtRadio.Text = xmlreader.GetValueAsString("mystreamradio", "Radiopath", Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Config) + "\\Radio");
        edtRecord.Text = xmlreader.GetValueAsString("mystreamradio", "Record", xmlreader.GetValueAsString("mystreamradio", "Record", Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Config) + "\\Record"));

        edtName.Text = xmlreader.GetValueAsString("mystreamradio", "pluginName", "My StreamRadio");
        lastChannel = xmlreader.GetValue("mystreamradio", "lastchannel");

        if (xmlreader.GetValue("mystreamradio", "autoOn") == "yes")
          chkAutoOn.Checked = true;
        else
          chkAutoOn.Checked = false;

        int option = xmlreader.GetValueAsInt("mystreamradio", "displayMode", 1);
        txtSeconds.Text = xmlreader.GetValueAsInt("mystreamradio", "displayTime", 1).ToString();

        switch (option)
        {
          case 1:
            optAlways.Checked = true;
            break;
          case 2:
            optTime.Checked = true;
            break;
          case 3:
            optNever.Checked = true;
            break;
        }

        optIcecast.Checked = xmlreader.GetValueAsBool("mystreamradio", "icecast", true);
        optShoutcast.Checked = xmlreader.GetValueAsBool("mystreamradio", "shoutcast", true);
        cmbFilter.SelectedIndex = xmlreader.GetValueAsInt("mystreamradio", "kpsFilter", 0);
      }
    }
    void SaveSettings()
    {
      if (edtRadio.Text.Length == 0)
        return;
      if (edtRecord.Text.Length == 0)
        return;

      using (MediaPortal.Profile.Settings xmlwriter = new MediaPortal.Profile.Settings(Config.GetFile(Config.Dir.Config, "MediaPortal.xml")))
      {
        xmlwriter.SetValue("mystreamradio", "Radiopath", edtRadio.Text);
        xmlwriter.SetValue("mystreamradio", "Record", edtRecord.Text);

        xmlwriter.SetValue("mystreamradio", "pluginName", edtName.Text);
        xmlwriter.SetValue("mystreamradio", "lastchannel", lastChannel);

        if (chkAutoOn.Checked == true)
          xmlwriter.SetValue("mystreamradio", "autoOn", "yes");
        else
          xmlwriter.SetValue("mystreamradio", "autoOn", "no");

        int time = 1;

        try
        {
          time = Convert.ToInt32(txtSeconds.Text);
          if (time == 0) time = 1;
        }
        catch { }

        xmlwriter.SetValue("mystreamradio", "displayTime", time);

        if (optAlways.Checked) xmlwriter.SetValue("mystreamradio", "displayMode", 1);
        if (optTime.Checked) xmlwriter.SetValue("mystreamradio", "displayMode", 2);
        if (optNever.Checked) xmlwriter.SetValue("mystreamradio", "displayMode", 3);

        xmlwriter.SetValueAsBool("mystreamradio", "icecast", optIcecast.Checked);
        xmlwriter.SetValueAsBool("mystreamradio", "shoutcast", optShoutcast.Checked);
        xmlwriter.SetValue("mystreamradio", "kpsFilter", cmbFilter.SelectedIndex);
      }
    }

    private void btnPls_Click(object sender, EventArgs e)
    {
      OpenFileDialog openFileDialog1 = new OpenFileDialog();

      openFileDialog1.InitialDirectory = "c:\\";
      openFileDialog1.Filter = "pls files (*.pls)|*.pls";
      openFileDialog1.FilterIndex = 2;
      openFileDialog1.RestoreDirectory = true;

      if (openFileDialog1.ShowDialog() == DialogResult.OK)
      {
        string line = "";

        StreamReader sr = new StreamReader(openFileDialog1.FileName, Encoding.GetEncoding("ISO8859-1"));
        Dictionary<int, Data> dic = new Dictionary<int, Data>();

        while ((line = sr.ReadLine()) != null)
        {
          // [playlist]
          //File1=http://208.80.52.108:80/KDLDFMCMP3
          //File2=http://208.80.52.108:3690/KDLDFMCMP3
          //File3=http://208.80.52.108:443/KDLDFMCMP3
          //Title1=KDLDFMCMP3
          //Title2=KDLDFMCMP3-Bak
          //Length1=-1
          //NumberOfEntries=4
          //Version=2

          string erg = "";
          int i = line.IndexOf("=");

          if (i > 0)
          {
            if (line.StartsWith("File"))
            {
              erg = line.Substring(4, i - 4);
            }
            if (line.StartsWith("Title"))
            {
              erg = line.Substring(5, i - 5);
            }
            if ((line.StartsWith("File")) || (line.StartsWith("Title")))
            {
              int nr = Convert.ToInt16(erg);
              Data d = null;

              if (dic.ContainsKey(nr))
              {
                d = dic[nr];
              }
              else
              {
                d = new Data();
                if (!dic.ContainsKey(nr)) dic.Add(nr, d);
              }
              if (line.StartsWith("File")) d.Link = line.Substring(i + 1, line.Length - i - 1);
              if (line.StartsWith("Title")) d.Name = line.Substring(i + 1, line.Length - i - 1);
            }

          }
        }

        sr.Close();

        XmlNode n = doc.SelectSingleNode("profile/station/name");
        n.InnerText = dic[1].Name;
        txtName.Text = dic[1].Name;

        n = doc.SelectSingleNode("profile/stream/url");
        n.InnerText = dic[1].Link;
        txtUrl.Text = dic[1].Link;
      }
    }
    private void btnXml_Click(object sender, EventArgs e)
    {
      OpenFileDialog openFileDialog1 = new OpenFileDialog();

      string path = Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Config);
      path += "\\Radio\\";

      openFileDialog1.InitialDirectory = path;
      openFileDialog1.Filter = "pls files (*.xml)|*.xml";
      openFileDialog1.FilterIndex = 2;
      openFileDialog1.RestoreDirectory = true;

      if (openFileDialog1.ShowDialog() == DialogResult.OK)
      {
        lastFile = openFileDialog1.SafeFileName;

        StreamReader sr = null;

        try
        {
          sr = new StreamReader(openFileDialog1.FileName);

          doc = new XmlDocument();
          doc.Load(sr);

          txtName.Text = doc.SelectSingleNode("profile/station/name").InnerText;
          txtShort.Text = doc.SelectSingleNode("profile/station/short").InnerText;
          txtDescription.Text = doc.SelectSingleNode("profile/station/description").InnerText;
          txtHomepage.Text = doc.SelectSingleNode("profile/station/homepage").InnerText;
          txtPosition.Text = doc.SelectSingleNode("profile/station/position").InnerText;
          txtLogo.Text = doc.SelectSingleNode("profile/station/logo").InnerText;
          txtBouquet.Text = doc.SelectSingleNode("profile/station/bouquet").InnerText;
          txtCategory.Text = doc.SelectSingleNode("profile/station/category").InnerText;
          txtLanguage.Text = doc.SelectSingleNode("profile/station/language").InnerText;
          txtCountry.Text = doc.SelectSingleNode("profile/station/country").InnerText;
          txtQuality.Text = doc.SelectSingleNode("profile/station/quality").InnerText;
          txtUrl.Text = doc.SelectSingleNode("profile/stream/url").InnerText;

          txtMethod.Text = doc.SelectSingleNode("profile/parser/method").InnerText;
          txtGet.Text = doc.SelectSingleNode("profile/parser/get").InnerText;
          txtSearch.Text = doc.SelectSingleNode("profile/parser/search").InnerText;
          txtOffset.Text = doc.SelectSingleNode("profile/parser/offset").InnerText;
          txtStart1.Text = doc.SelectSingleNode("profile/parser/start").InnerText;
          txtStart2.Text = doc.SelectSingleNode("profile/parser/start2").InnerText;
          txtStop.Text = doc.SelectSingleNode("profile/parser/stop").InnerText;
          txtDevider.Text = doc.SelectSingleNode("profile/parser/devider").InnerText;
          txtImage.Text = doc.SelectSingleNode("profile/parser/image").InnerText;
          txtImageUrl.Text = doc.SelectSingleNode("profile/parser/imageUrl").InnerText;
          txtSwap.Text = doc.SelectSingleNode("profile/parser/swap").InnerText;
        }
        catch
        {
          MessageBox.Show("Error during reading xml. Please check the file !", "Error", MessageBoxButtons.OK);
        }
        finally
        {
          if (sr != null)
            sr.Close();
        }
      }
    }
    private void btnWrite_Click(object sender, EventArgs e)
    {
      string path = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
      path += "\\Team Mediaportal\\Mediaportal\\Radio\\";

      SaveFileDialog savefiledlg = new SaveFileDialog();
      savefiledlg.InitialDirectory = path;
      savefiledlg.Filter = "xml files (*.xml)|*.xml";
      savefiledlg.FilterIndex = 2;
      savefiledlg.RestoreDirectory = true;

      if (lastFile != string.Empty) savefiledlg.FileName = lastFile;

      if (savefiledlg.ShowDialog() == DialogResult.OK)
      {
        doc.SelectSingleNode("profile/station/name").InnerText = txtName.Text;
        doc.SelectSingleNode("profile/station/short").InnerText = txtShort.Text;
        doc.SelectSingleNode("profile/station/description").InnerText = txtDescription.Text;
        doc.SelectSingleNode("profile/station/homepage").InnerText = txtHomepage.Text;
        doc.SelectSingleNode("profile/station/position").InnerText = txtPosition.Text;
        doc.SelectSingleNode("profile/station/logo").InnerText = txtLogo.Text;
        doc.SelectSingleNode("profile/station/bouquet").InnerText = txtBouquet.Text;
        doc.SelectSingleNode("profile/station/category").InnerText = txtCategory.Text;
        doc.SelectSingleNode("profile/station/language").InnerText = txtLanguage.Text;
        doc.SelectSingleNode("profile/station/country").InnerText = txtCountry.Text;
        doc.SelectSingleNode("profile/station/quality").InnerText = txtQuality.Text;

        doc.SelectSingleNode("profile/stream/url").InnerText = txtUrl.Text;

        doc.SelectSingleNode("profile/parser/method").InnerText = txtMethod.Text;
        doc.SelectSingleNode("profile/parser/get").InnerText = txtGet.Text;
        doc.SelectSingleNode("profile/parser/search").InnerText = txtSearch.Text;
        doc.SelectSingleNode("profile/parser/offset").InnerText = txtOffset.Text;
        doc.SelectSingleNode("profile/parser/start").InnerText = txtStart1.Text;
        doc.SelectSingleNode("profile/parser/start2").InnerText = txtStart2.Text;
        doc.SelectSingleNode("profile/parser/stop").InnerText = txtStop.Text;
        doc.SelectSingleNode("profile/parser/devider").InnerText = txtDevider.Text;
        doc.SelectSingleNode("profile/parser/image").InnerText = txtImage.Text;
        doc.SelectSingleNode("profile/parser/imageUrl").InnerText = txtImageUrl.Text;
        doc.SelectSingleNode("profile/parser/swap").InnerText = txtSwap.Text;

        XmlWriterSettings xmlsettings = new XmlWriterSettings();
        xmlsettings.Encoding = Encoding.UTF8;
        xmlsettings.Indent = true;
        xmlsettings.IndentChars = "   ";
        xmlsettings.NewLineChars = "\r\n";
        XmlWriter xw = XmlWriter.Create(savefiledlg.FileName, xmlsettings);
        using (xw)
        {
          doc.WriteTo(xw);
        }
      }
    }

    // needed to adress embedded resources (e.g. pictures)
    protected Stream GetEmbeddedResourceStream(string ResourceName)
    {
      return System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName);
    }

    private void btnThumb_Click(object sender, EventArgs e)
    {
      OpenFileDialog openFileDialog1 = new OpenFileDialog();

      string path = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
      path += "\\Team Mediaportal\\Mediaportal\\Thumbs\\Radio\\";

      openFileDialog1.InitialDirectory = path;
      openFileDialog1.Filter = "jpg files (*.jpg)|*.jpg|png files (*.png)|*.png|gif files (*.gif)|*.gif";
      openFileDialog1.FilterIndex = 2;
      openFileDialog1.RestoreDirectory = true;

      if (openFileDialog1.ShowDialog() == DialogResult.OK)
      {
        try
        {
          string name = Path.GetFileName(openFileDialog1.FileName);
          txtLogo.Text = name;
          if (!File.Exists(path + name))
            File.Copy(openFileDialog1.FileName, path + name);

        }
        catch
        { }
      }

    }
    private void btnCheck_Click(object sender, EventArgs e)
    {
      txtActArtist.Text = "reading...";
      txtActTitle.Text = "...";

      txtActArtist.Update();

      Station station = new Station();
      station.Search = txtSearch.Text;
      station.Offset = txtOffset.Text;
      station.Start1 = txtStart1.Text;
      station.Start2 = txtStart2.Text;
      station.GetURL = txtGet.Text;
      station.Method = txtMethod.Text;
      station.Image = txtImage.Text;
      station.Stop = txtStop.Text;
      station.Swap = txtSwap.Text;
      station.Devider = txtDevider.Text;

      Parser parser = Parser.GetInstance();
      parser.StartParser(station);

      txtActArtist.Text = station.Artist;
      txtActTitle.Text = station.Title;

    }


  }
}