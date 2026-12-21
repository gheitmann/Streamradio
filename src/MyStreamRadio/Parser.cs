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
using System.Net;
using System.Text;
using System.Threading;
using System.Web;
using System.Xml;
using MediaPortal.Player;
//Bass class to record via lame.exe
//using Un4seen.Bass;

namespace MediaPortal.GUI.MyStreamRadio
{
    public class Parser
    {
        #region Declarations
        public static Parser instance = new Parser();

        private Station _station;
        private string _parserPathName;
        private string HTML;

        private Thread _thread;
        #endregion

        public static Parser GetInstance()
        {
            return instance;
        }
        private Parser()
        {
            _parserPathName = Configuration.Config.GetFolder(MediaPortal.Configuration.Config.Dir.Config) + "\\Log\\Parser.log";
        }

        public void SetParser(string Filename)
        {
            _Artist = string.Empty;
            _Title = string.Empty;

            if (_thread != null)
                _thread.Abort();

            if (Filename.ToLower().Contains("xml"))
            {
                // get station
                _station = new Station(Filename);

                _thread = new System.Threading.Thread(_threadMethod);
                _thread.Start();

            }
        }

        private void _threadMethod()
        {
            while (0 != 1)
            {
                try
                {
                    if (_station != null)
                    {
                        if (_station.GetURL != "")
                        {
                            StartParser(_station);
                            _Artist = _station.Artist;
                            _Title = _station.Title;
                        }
                    }

                    // wait for 50 * 100ms, close thread if needed
                    for (int i = 0; i < 50; i++)
                    {
                        Thread.Sleep(100);

                        if (!g_Player.Playing)
                            _thread.Abort();
                    }
                }
                catch
                {
                    Debug.WriteLine("Abort parser thread");
                    // interrupted
                }
            }
        }

        #region Parser section
        public Station StartParser(Station actStation)
        {
            ParserLogClear();

            switch (actStation.Method)
            {
                case "0":
                    ParserLog("no parsing active");
                    break;
                case "1":
                    actStation = Method01(actStation);
                    break;
                case "2":
                    actStation = Method02(actStation);
                    break;
                case "3":
                    actStation = Method03(actStation);
                    break;
                case "4":
                    actStation = Method04(actStation);
                    break;
                case "5":
                    actStation = Method05(actStation);
                    break;
                case "10":
                    actStation = Method10(actStation);
                    break;

                default:
                    ParserLog("not yet supported parsing");
                    break;
            }
            return actStation;
        }

        private Station Method01(Station actStation)
        {
            ParserLog("Method 1");
            if (actStation.GetURL != "")
            {
                ParserLog("Request data from " + actStation.GetURL);

                Request req = new Request(actStation.GetURL, "", "");
                HTML = req.PostData();

                if (HTML.Length != 0)
                {
                    try
                    {
                        string[] lines = HTML.Split('\n');
                        string line;

                        string data = string.Empty;

                        string a = string.Empty;
                        string t = string.Empty;

                        int x = 0;
                        int y = 0;

                        ParserLog("Method 1: searching for " + actStation.Search);

                        for (int i = 0; i < lines.Length; i++)
                        {
                            line = lines[i];
                            line = HttpUtility.HtmlDecode(line);
                            line = HttpUtility.UrlDecode(line);

                            x = line.IndexOf(actStation.Search);

                            if ((x >= 0) && (actStation.Search != ""))
                            {
                                ParserLog("Method 1: found search " + (i + 1));

                                i = i + Convert.ToInt16(actStation.Offset);

                                line = lines[i];
                                line = HttpUtility.HtmlDecode(line);
                                line = HttpUtility.UrlDecode(line);

                                ParserLog("Method 1: check now " + (i + 1) + ":" + line);

                                x = line.IndexOf(actStation.Start1);
                                if (x >= 0)
                                {
                                    if (actStation.Stop == string.Empty) y = line.Length;
                                    else y = line.IndexOf(actStation.Stop, x + actStation.Start1.Length);

                                }

                                if ((x >= 0) && (y >= 0) && (y > x))
                                {
                                    data = line.Substring(x + actStation.Start1.Length, y - x - +actStation.Start1.Length);
                                    ParserLog("Method 1: found data " + data);

                                    x = data.IndexOf(actStation.Devider);
                                    if (x > 0)
                                    {
                                      if (t == string.Empty)
                                      {
                                        t = ConvStr(data.Substring(x + actStation.Devider.Length));
                                        a = ConvStr(data.Substring(0, x));
                                        ParserLog("Method 1: found title= " + t + " artist= " + a);
                                      }
                                    }

                                    if (actStation.Image != "")
                                    {
                                        x = line.IndexOf(actStation.Image);
                                        if (y >= 0)
                                            y = line.IndexOf(actStation.Stop, x + actStation.Image.Length);

                                        int z = line.IndexOf("\"", x + actStation.Image.Length);

                                        if ((y == -1) || (z < y))
                                            y = z;
                                        if ((x >= 0) && (y >= 0) && (y > x))
                                        {
                                            string link = line.Substring(x + actStation.Image.Length, y - x - actStation.Image.Length);
                                            if (link.Substring(0, 4) != "http")
                                                actStation.Picture = actStation.ImageBase + link;
                                            else
                                                actStation.Picture = link;

                                            ParserLog("Method 1: found image: " + actStation.Picture);
                                        }
                                    }
                                    else
                                    {
                                        ParserLog("Method 1: no image parsing active");
                                    }
                                }
                                else
                                {
                                    ParserLog("Method 1: nothing found like (" + actStation.Start1 + "/" + actStation.Stop + ")");
                                    //actStation.Artist = "...";
                                    //actStation.Title = "...";
                                }
                            }
                        }
                        if ((a != "") && (t != ""))
                        {
                            if (actStation.Swap != "yes")
                            {
                                actStation.Artist = a;
                                actStation.Title = t;
                            }
                            else
                            {
                                actStation.Artist = t;
                                actStation.Title = a;
                            }
                        }
                        else
                        {
                            actStation.Artist = "...";
                            actStation.Title = "...";
                        }
                    }
                    catch (Exception ex)
                    {
                        ParserLog("Error in parser 01 " + ex);
                    }



                }
                else
                {
                    ParserLog("no HTML data");
                }
            }
            else
            {
                ParserLog("no GetURL");
            }

            return actStation;
        }
        private Station Method02(Station actStation)
        {
            ParserLog("Method 2");
            if (actStation.GetURL != "")
            {
                ParserLog("Request data from " + actStation.GetURL);

                Request req = new Request(actStation.GetURL, "", "");
                HTML = req.PostData();

                if (HTML.Length != 0)
                {
                    ParserLog("Method 2: searching for " + actStation.Start1 + " and " + actStation.Start2);

                    try
                    {
                        string[] lines = HTML.Split('\n');
                        string line;

                        string a = "";
                        string t = "";
                        string p = "";

                        int x = 0;
                        int y = 0;

                        bool search = false;

                        for (int i = 0; i < lines.Length; i++)
                        {
                            line = lines[i];

                            line = HttpUtility.HtmlDecode(line);
                            line = HttpUtility.UrlDecode(line);

                            if (line.Contains(actStation.Search))
                                search = true;
                            if (actStation.Search == string.Empty)
                                search = true;

                            if (search)
                            {
                                x = line.IndexOf(actStation.Start1);
                                if ((x >= 0) && (line.Length > (x + 2)) && (a == ""))
                                {
                                    ParserLog("Method 2: found start at line " + (i + 1));
                                    y = line.IndexOf(actStation.Stop, x + actStation.Start1.Length + 2);
                                    if ((a == "") && (y > x))
                                        a = ConvStr(line.Substring(x + actStation.Start1.Length, y - x - actStation.Start1.Length));
                                }

                                x = line.IndexOf(actStation.Start2);
                                if ((x >= 0) && (line.Length > (x + 2)) && (t == ""))
                                {
                                    ParserLog("Method 2: found start2 at line " + (i + 1));
                                    y = line.IndexOf(actStation.Stop, x + actStation.Start2.Length + 1);
                                    if (y == -1)
                                        y = line.Length;
                                    if ((t == "") && (y > x))
                                        t = ConvStr(line.Substring(x + actStation.Start2.Length, y - x - actStation.Start2.Length));
                                }

                                x = line.IndexOf(actStation.Image);
                                if ((x >= 0) && (actStation.Image != ""))
                                {
                                    y = line.IndexOf(actStation.Stop, x + actStation.Image.Length);
                                    actStation.Picture = actStation.ImageBase + line.Substring(x + actStation.Image.Length, y - x - +actStation.Image.Length);

                                    ParserLog("Method 2: found image: " + actStation.Picture);

                                    // special for one station
                                    if ((p.Length > 6) && (p.Substring(p.Length - 9, 9) == "noimg.jpg"))
                                        actStation.Picture = "";
                                }
                            }

                            // we dont care
                            //if (actStation.Image == "") ParserLog("Method 2: no image parsing active");

                            if ((a != "") && (t != ""))
                            {
                                if (actStation.Swap != "yes")
                                {
                                    actStation.Artist = a;
                                    actStation.Title = t;
                                }
                                else
                                {
                                    actStation.Artist = t;
                                    actStation.Title = a;
                                }
                                ParserLog("Method 2: found title= " + actStation.Title + " artist= " + actStation.Artist);
                                break;
                            }  
                        }
                        if ((a == "") || (t == ""))
                        {
                            ParserLog("Method 2: nothing found like (" + actStation.Start1 + "/" + actStation.Start2 + ")");
                            actStation.Artist = "...";
                            actStation.Title = "...";
                        }
                    }
                    catch (Exception ex)
                    {
                        ParserLog("Error in parser 02 " + ex);
                    }
                }
                else
                {
                    ParserLog("no HTML data");
                }
            }
            else
            {
                ParserLog("no GetURL");
            }

            return actStation;
        }
        private Station Method03(Station actStation)
        {
            ParserLog("Method 3");
            if (actStation.GetURL != "")
            {
                ParserLog("Request data from " + actStation.GetURL);

                Request req = new Request(actStation.GetURL, "", "");
                HTML = req.PostData();

                if (HTML.Length != 0)
                {
                    ParserLog("Method 3: searching for " + actStation.Start1 + " and " + actStation.Start2);

                    try
                    {
                        string[] lines = HTML.Split('\n');
                        string line;

                        int x = 0;
                        int y = 0;

                        string a = string.Empty;
                        string t = string.Empty;

                        for (int i = 0; i < lines.Length; i++)
                        {
                            line = lines[i];

                            line = HttpUtility.HtmlDecode(line);
                            line = HttpUtility.UrlDecode(line);

                            x = line.IndexOf(actStation.Start1);
                            if (x >= 0)
                            {
                                y = line.IndexOf(actStation.Stop, x + actStation.Start1.Length);
                                if ((x >= 0) && (y == -1))
                                    y = line.Length;
                                if ((x >= 0) && (y >= 0) && (y > x))
                                {
                                    t = ConvStr(line.Substring(x + actStation.Start1.Length, y - x - actStation.Start1.Length));
                                    ParserLog("Method 3: found title " + t + " at " + (i + 1));
                                }
                            }
                            x = line.IndexOf(actStation.Start2);
                            if (x >= 0)
                            {
                                y = line.IndexOf(actStation.Stop, x + actStation.Start2.Length);
                                if ((x >= 0) && (y == -1))
                                    y = line.Length;
                                if ((x >= 0) && (y >= 0) && (y > x))
                                {
                                    a = ConvStr(line.Substring(x + actStation.Start2.Length, y - x - actStation.Start2.Length));
                                    ParserLog("Method 3: found artist " + a + " at " + (i + 1));
                                }
                            }
                            if (actStation.Image != "")
                            {
                                x = line.IndexOf(actStation.Image);
                                if (x >= 0)
                                {
                                    y = line.IndexOf(actStation.Stop, x + actStation.Image.Length);
                                    if ((x >= 0) && (y >= 0) && (y > x) && (actStation.Image != ""))
                                    {
                                        string pic = line.Substring(x + actStation.Image.Length, y - x - actStation.Image.Length);
                                        if (pic.Length > 4)
                                        {
                                            actStation.Picture = actStation.ImageBase + pic;
                                            ParserLog("Method 3: found image: " + actStation.Picture);
                                        }
                                        else
                                            actStation.Picture = "";
                                    }
                                }
                            }
                        }

                        if ((a != "") && (t != ""))
                        {
                            if (actStation.Swap != "yes")
                            {
                                actStation.Artist = a;
                                actStation.Title = t;
                            }
                            else
                            {
                                actStation.Artist = t;
                                actStation.Title = a;
                            }
                        }
                        else
                        {
                            actStation.Artist = "...";
                            actStation.Title = "...";
                        }

                        if (actStation.Image == "")
                        {
                            ParserLog("Method 3: no image parsing active");
                        }
                    }
                    catch (Exception ex)
                    {
                        ParserLog("Error in parser 03 " + ex);
                    }
                }
                else
                {
                    ParserLog("no HTML data");
                }
            }
            else
            {
                ParserLog("no GetURL");
            }

            return actStation;
        }
        private Station Method04(Station actStation)
        {
            ParserLog("Method 4");
            if (actStation.GetURL != "")
            {
                ParserLog("Request data from " + actStation.GetURL);

                try
                {

                    Uri uri = new Uri(actStation.GetURL);
                    WebRequest request = WebRequest.Create(uri);
                    request.Credentials = new NetworkCredential("", "");
                    request.Timeout = 2000;

                    WebResponse response = request.GetResponse();
                    Stream receiveStream = response.GetResponseStream();
                    Encoding encode = System.Text.Encoding.GetEncoding("utf-8");

                    XmlTextReader xr = new XmlTextReader(receiveStream);

                    string a = "";
                    string t = "";

                    int cnt = 0;

                    string var = "";

                    while (!xr.EOF)
                    {
                        cnt++;
                        xr.Read();

                        if (xr.NodeType == XmlNodeType.Element)
                        {
                            var = var + xr.Name + "/";
                        }
                        if (xr.NodeType == XmlNodeType.EndElement)
                        {
                            int f = var.LastIndexOf(xr.Name);
                            var = var.Substring(0, f);
                            //var = var.Replace(xr.Name + "/", "");
                        }
                        if ((xr.NodeType == XmlNodeType.CDATA) || (xr.NodeType == XmlNodeType.Text))
                        {
                            if (var == actStation.Start2)
                            {
                                if (a == "")
                                {
                                    a = ConvStr(xr.Value.ToString());
                                    ParserLog("Method 4: found artist at " + cnt + ": " + a);
                                }
                                actStation.Artist = a;
                            }
                            if (var == actStation.Start1)
                            {

                                if (t == "")
                                {
                                    t = ConvStr(xr.Value.ToString());
                                    ParserLog("Method 4: found title at " + cnt + ": " + t);
                                }
                                actStation.Title = t;
                            }
                            if (var == actStation.Image)
                            {
                                if (xr.Value.ToString().Substring(0, 4) != "http")
                                    actStation.Picture = actStation.ImageBase + xr.Value.ToString();
                                else
                                    actStation.Picture = xr.Value.ToString();
                                if (actStation.Picture.Substring(actStation.Picture.Length - 4, 1) != ".")
                                {
                                    if (actStation.Picture.Substring(actStation.Picture.Length - 1, 1) != "/")
                                        actStation.Picture += "/";
                                }
                                ParserLog("Method 4: found image at " + cnt + ": " + actStation.Picture);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    ParserLog("Error in parser 04 " + ex);
                }
            }
            else
            {
                ParserLog("no GetURL");
            }

            return actStation;
        }
        private Station Method05(Station actStation)
        {
            ParserLog("Method 5");
            if (actStation.GetURL != "")
            {
                ParserLog("Request data from " + actStation.GetURL);

                Request req = new Request(actStation.GetURL, "", "");
                HTML = req.PostData();

                if (HTML.Length != 0)
                {
                    try
                    {
                        string[] lines = HTML.Split('\n');
                        string line;

                        string a = "";
                        string t = "";

                        int x = 0;
                        int y = 0;

                        for (int i = 0; i < lines.Length; i++)
                        {
                            line = lines[i];

                            line = HttpUtility.HtmlDecode(line);
                            line = HttpUtility.UrlDecode(line);

                            x = line.IndexOf(actStation.Search);

                            if ((x >= 0) && (actStation.Search != ""))
                            {
                                i += Convert.ToInt16(actStation.Offset);

                                line = lines[i];
                                line = HttpUtility.HtmlDecode(line);
                                line = HttpUtility.UrlDecode(line);

                                x = line.IndexOf(actStation.Start1);
                                if (x >= 0)
                                {
                                    y = line.IndexOf(actStation.Stop, x + actStation.Start1.Length + 1);
                                    if (a == "")
                                        actStation.Artist = ConvStr(line.Substring(x + actStation.Start1.Length, y - x - actStation.Start1.Length));
                                }

                                i += 1;
                                line = lines[i];
                                line = HttpUtility.HtmlDecode(line);
                                line = HttpUtility.UrlDecode(line);

                                x = line.IndexOf(actStation.Start2);
                                if (x >= 0)
                                {
                                    y = line.IndexOf(actStation.Stop, x + actStation.Start2.Length + 1);
                                    if (t == "")
                                        actStation.Title = ConvStr(line.Substring(x + actStation.Start2.Length, y - x - actStation.Start2.Length));
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        ParserLog("Error in parser 05 " + ex);
                    }
                }
                else
                {
                    ParserLog("no HTML data");
                }
            }
            else
            {
                ParserLog("no GetURL");
            }

            return actStation;
        }
        private Station Method10(Station actStation)
        {
            ParserLog("Method 10");

        //    try
        //    {
        //        int _stream = (int)MediaPortal.Visualization.VisualizationBase.Bass.CurrentAudioStream;
        //        if (_stream != 0)
        //        {
        //            string[] meta = Bass.BASS_ChannelGetTagsMETA(_stream);
        //            for (int i = 0; i < meta.Length; i++)
        //            {
        //                string[] m = meta[i].Split(';');
        //                for (int j = 0; j < m.Length; j++)
        //                {
        //                    if (m[j].Contains("StreamTitle="))
        //                    {
        //                        string artistTitle = m[j].Replace("StreamTitle=", "");

        //                        if ((artistTitle.Length > 0) && (artistTitle[0] == '\'')) artistTitle = artistTitle.Substring(1);
        //                        if ((artistTitle.Length > 0) && (artistTitle[artistTitle.Length - 1] == '\'')) artistTitle = artistTitle.Substring(0, artistTitle.Length - 1);

        //                        string[] each = artistTitle.Split('-');
        //                        if (each.Length == 2)
        //                        {
        //                          actStation.Artist = ConvStr(each[0]);
        //                          actStation.Title = ConvStr(each[1]);
        //                        }
        //                    }
        //                }
        //            }
        //        }


        //    }
        //    catch (Exception ex)
        //    {
        //        ParserLog("Error in parser 10 " + ex);
        //    }

            return actStation;
        }

        private string ConvStr(string Input)
        {
            // some optimize for the string
            Input = Input.Trim();

            Input = Input.Replace("+", " ");
            Input = Input.Replace("<", " ");
            Input = Input.Replace(">", " ");
            Input = Input.Replace("&quot;", "\"");
            Input = Input.Replace("&amp;", "&");
            Input = Input.Replace("[", "");
            Input = Input.Replace("]", "");
            Input = Input.Replace("\"", "");

            Input = Input.ToLower();
            String Output = "";
            bool upper = true;

            for (int i = 0; i < Input.Length; i++)
            {
                string s = Input[i].ToString();

                if ((s == " ") || (s == ",") || (s == "(") || (s == "/"))
                    upper = true;

                if ((upper == true) & !((s == " ") || (s == ",") || (s == "(") || (s == "/")))
                {
                    Output = Output + s.ToUpper();
                    upper = false;
                }
                else
                    Output = Output + s;

            }

            return Output;

        }
        #endregion

        #region LogFile
        private void ParserLogClear()
        {
            try
            {
                if (File.Exists(_parserPathName)) File.Delete(_parserPathName);
                Console.WriteLine("Parser : Clear -----------------------------------------------------------------------------");
            }
            catch { }
        }
        private void ParserLog(string sMsg)
        {
            string sLogFormat = DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToLongTimeString() + " ==> ";

            Console.WriteLine("Parser : " + sMsg);

            StreamWriter sw = new StreamWriter(_parserPathName, true);
            sw.WriteLine(sLogFormat + sMsg);
            sw.Flush();
            sw.Close();
        }
        #endregion

        #region properties
        private string _FileName = "";
        public string FileName
        {
            get { return _FileName; }
            set { _FileName = value; }
        }

        private string _Artist = "";
        public string Artist
        {
            get { return _Artist; }
            set { _Artist = value; }
        }

        private string _Title = "";
        public string Title
        {
            get { return _Title; }
            set { _Title = value; }
        }
        #endregion
    }
}
