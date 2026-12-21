#region Copyright (C) 2005-2008 Team MediaPortal

/* 
 *	Copyright (C) 2005-2008 Team MediaPortal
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
using System.Diagnostics;
using System.IO;
using System.Xml;

namespace MediaPortal.GUI.MyStreamRadio
{
  public class Station
  {
    public Station(string Filename)
    {
      //string path = Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Config);
      //path += "\\radio";  //+ Filename + ".xml";

      string path = Path.GetDirectoryName(Filename);
      string fname = Path.GetFileName(Filename);

      DirectoryInfo dirInfo = new DirectoryInfo(path);
      FileInfo[] fileInfo = dirInfo.GetFiles(fname,SearchOption.AllDirectories);

      //if(fileInfo.Length==0) return;
      //path = fileInfo[0].FullName;

      //if (File.Exists(path))
      if (fileInfo.Length > 0)
      { // file could be found
        path = fileInfo[0].FullName;
        QueryXml(path);
      }
      else
      {
        string[] arr; // get all files from directory
        arr = Directory.GetFiles(Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Config) + "\\Radio", "*.xml");

        if (arr.Length != 0)
        {
          Debug.WriteLine("Start parsing " + arr.Length.ToString() + " stations");

          for (int i = 0; i <= arr.GetUpperBound(0); i++)
          {
            try
            {
              XmlDocument doc = new XmlDocument();
              try
              {
                doc.Load(arr[i]);
                

                string name = doc.SelectSingleNode("profile/station/name").InnerText;
                string sname = doc.SelectSingleNode("profile/station/short").InnerText;
                if (Filename == sname)
                {
                  path = Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Config);
                  path += "\\radio\\" + name + ".xml";

                  QueryXml(path);
                  return;
                }

              }
              catch (Exception e)
              {
                // no file ???
                Debug.WriteLine("Error process file " + arr[i] + "\n" + e.Message);
              }
            }
            catch
            {

            }
          }
        }
      }
    }
    public Station()
    {
    }

    private void QueryXml(string XmlFile)
    {
      if (File.Exists(XmlFile))
      {
        try
        {
          XmlDocument doc = new XmlDocument();
          doc.Load(XmlFile);

          string value = "";

          #region station
          XmlNodeList nodelist = doc.GetElementsByTagName("station");
          foreach (XmlNode docnode in nodelist)
          {
            foreach (XmlNode datanode in docnode)
            {
              value = datanode.InnerText.ToString();
              switch (datanode.Name)
              {
                case "name":
                  _Name = value;
                  break;
                case "short":
                  _NameShort = value;
                  break;
                case "description":
                  _Description = value;
                  break;
                case "homepage":
                  _Homepage = value;
                  break;
                case "position":
                  _Position = value;
                  break;
                case "logo":
                  _Logo = value;
                  break;
                case "bouquet":
                  _Bouquet = value;
                  break;
                case "category":
                  _Category = value;
                  break;
                case "language":
                  _Language = value;
                  break;
                case "country":
                  _Country = value;
                  break;
                case "quality":
                  _Quality = value;
                  break;
              }
            }
          }
          #endregion

          #region stream
          nodelist = doc.GetElementsByTagName("stream");
          foreach (XmlNode docnode in nodelist)
          {
            foreach (XmlNode datanode in docnode)
            {
              value = datanode.InnerText.ToString();
              switch (datanode.Name)
              {
                case "url":
                  _URL = value;
                  break;
              }
            }
          }
          #endregion

          #region parser
          nodelist = doc.GetElementsByTagName("parser");
          foreach (XmlNode docnode in nodelist)
          {
            foreach (XmlNode datanode in docnode)
            {
              value = datanode.InnerText;
              switch (datanode.Name)
              {
                case "method":
                  _Method = value;
                  break;
                case "get":
                  _GetURL = value;
                  break;
                case "search":
                  _Search = value;
                  break;
                case "offset":
                  _Offset = value;
                  break;
                case "start":
                  _Start1 = value;
                  break;
                case "start2":
                  _Start2 = value;
                  break;
                case "stop":
                  _Stop = value;
                  break;
                case "devider":
                  _Devider = value;
                  break;
                case "image":
                  _Image = value;
                  break;
                case "swap":
                  _Swap = value;
                  break;
              }
            }
          }
          #endregion
        }
        catch
        {
          // could not read
        }
      }
      else
      {
        Debug.WriteLine(XmlFile + " not exist");
      }
    }

    #region station vars

    private string _Name;
    public string Name
    {
      get
      {
        return _Name;
      }
      set
      {
        _Name = value;
      }
    }

    private string _NameShort;
    public string NameShort
    {
      get
      {
        return _NameShort;
      }
      set
      {
        _NameShort = value;
      }
    }

    private string _Description;
    public string Description
    {
      get
      {
        return _Description;
      }
      set
      {
        _Description = value;
      }
    }

    private string _Homepage;
    public string Homepage
    {
      get
      {
        return _Homepage;
      }
      set
      {
        _Homepage = value;
      }
    }

    private string _Position;
    public string Position
    {
      get
      {
        return _Position;
      }
      set
      {
        _Position = value;
      }
    }

    private string _Logo;
    public string Logo
    {
      get
      {
        return _Logo;
      }
      set
      {
        _Logo = value;
      }
    }

    private string _Bouquet;
    public string Bouquet
    {
      get
      {
        return _Bouquet;
      }
      set
      {
        _Bouquet = value;
      }
    }

    private string _Category;
    public string Category
    {
      get
      {
        return _Category;
      }
      set
      {
        _Category = value;
      }
    }

    private string _Language;
    public string Language
    {
      get
      {
        return _Language;
      }
      set
      {
        _Language = value;
      }
    }

    private string _Country;
    public string Country
    {
      get
      {
        return _Country;
      }
      set
      {
        _Country = value;
      }
    }

    private string _Quality;
    public string Quality
    {
      get
      {
        return _Quality;
      }
      set
      {
        _Quality = value;
      }
    }

    #endregion

    #region stream vars

    private string _URL;
    public string URL
    {
      get
      {
        return _URL;
      }
      set
      {
        _URL = value;
      }
    }

    private string _Token;
    public string Token
    {
      get
      {
        return _Token;
      }
      set
      {
        _Token = value;
      }
    }

    private string _Option;
    public string Option
    {
      get
      {
        return _Option;
      }
      set
      {
        _Option = value;
      }
    }

    #endregion

    #region parser vars

    private string _Method;
    public string Method
    {
      get
      {
        return _Method;
      }
      set
      {
        _Method = value;
      }
    }

    private string _GetURL;
    public string GetURL
    {
      get
      {
        return _GetURL;
      }
      set
      {
        _GetURL = value;
      }
    }

    private string _Search;
    public string Search
    {
      get
      {
        return _Search;
      }
      set
      {
        _Search = value;
      }
    }

    private string _Offset;
    public string Offset
    {
      get
      {
        return _Offset;
      }
      set
      {
        _Offset = value;
      }
    }

    private string _Start1;
    public string Start1
    {
      get
      {
        return _Start1;
      }
      set
      {
        _Start1 = value;
      }
    }

    private string _Start2;
    public string Start2
    {
      get
      {
        return _Start2;
      }
      set
      {
        _Start2 = value;
      }
    }

    private string _Stop;
    public string Stop
    {
      get
      {
        return _Stop;
      }
      set
      {
        _Stop = value;
      }
    }

    private string _Devider;
    public string Devider
    {
      get
      {
        return _Devider;
      }
      set
      {
        _Devider = value;
      }
    }

    private string _Image;
    public string Image
    {
      get
      {
        return _Image;
      }
      set
      {
        _Image = value;
      }
    }

    private string _ImageBase;
    public string ImageBase
    {
      get
      {
        return _ImageBase;
      }
      set
      {
        _ImageBase = value;
      }
    }

    private string _Title;
    public string Title
    {
      get
      {
        return _Title;
      }
      set
      {
        _Title = value;
      }
    }

    private string _Artist;
    public string Artist
    {
      get
      {
        return _Artist;
      }
      set
      {
        _Artist = value;
      }
    }

    private string _Picture;
    public string Picture
    {
      get
      {
        return _Picture;
      }
      set
      {
        _Picture = value;
      }
    }

    private string _Swap;
    public string Swap
    {
      get
      {
        return _Swap;
      }
      set
      {
        _Swap = value;
      }
    }

    #endregion

  }
}
