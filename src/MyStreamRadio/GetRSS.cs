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
using System.Xml;

namespace MediaPortal.GUI.MyStreamRadio
{
  class GetRSS
  {
    private string GetURL;

    public GetRSS(string URL)
    {
      GetURL = URL;
    }

    public string Get()
    {
      string ret = "";

      XmlDocument doc = new XmlDocument();
      try
      {
        doc.Load(GetURL);

        string value = "";

        XmlNodeList nodelist = doc.GetElementsByTagName("item");
        foreach (XmlNode docnode in nodelist)
        {
          foreach (XmlNode datanode in docnode)
          {
            value = datanode.InnerText.ToString();

            switch (datanode.Name)
            {
              case "title":
                ret = ret + value + " +++ ";
                break;
              default:
                //Console.WriteLine("Settings: no parameter : " + datanode.Name);
                break;
            }
          }
        }
      }
      catch (Exception ex)
      {
        Console.WriteLine("Error reading settings : " + ex.Message);
      }

      return ret;

    }
  }
}
