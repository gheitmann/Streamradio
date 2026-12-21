using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using MediaPortal.Configuration;
using MediaPortal.Util;
using MediaPortal.GUI.Library;
using System.Web.Script.Serialization;
using System.Net;
using System.IO;
using System.ComponentModel;

namespace MediaPortal.GUI.MyStreamRadio
{
    public class AudioAddictAPI
    {
        // some info taken from http://difm.eu/dox/ , the rest - personal experimenting
        private const string NetworksURL = @"http://api.audioaddict.com/v1/networks";
        public static string APIBaseUrl = @"http://api.audioaddict.com/";
        public static JavaScriptSerializer js = new JavaScriptSerializer();
        const string PluginSubfolder = "MyStreamRadio\\";
        //public static string StreamBaseUrl = "http://listen.di.fm/";
        //string  Config.GetSubFolder(Config.Dir.Thumbs, PluginSubfolder + @"sources\tv\");

        public static void LoadInternalStations()
        {
            BackgroundWorker AADownloader = new BackgroundWorker();
            AADownloader.DoWork += new DoWorkEventHandler(ad_DoWork);
            AADownloader.RunWorkerAsync();
            AADownloader.Dispose();
            
        }
        private static void ad_DoWork(object sender, DoWorkEventArgs e)
        {
            var networkList = new List<AANetwork>();
            networkList.AddRange(js.Deserialize<AANetwork[]>(GetResponse(NetworksURL)));
            Log.Debug("Server response contains {0} networks.", networkList.Count);

            foreach (var network in networkList)
            {
                var nw = new RadioNetwork { ListenURL = network.listen_url, Key = network.key, Name = network.name };
                ProcessNetwork(nw);
            }
        }
        

        public static List<AANetwork> GetNetworks()
        {
            return js.Deserialize<AANetwork[]>(GetResponse(NetworksURL)).ToList();
        }

        public static List<AAChannel> GetChannels(string networkName)
        {
            var wc = new WebClient();
            var channelList = new List<AAChannel>();
            AANetwork selNet = GetNetworks().First(n => n.name == networkName);
            var nw = new RadioNetwork { ListenURL = selNet.listen_url, Key = selNet.key, Name = selNet.name };
            channelList.AddRange(js.Deserialize<AAChannel[]>(GetResponse(nw.ChannelListURL)));
            channelList.Sort(AAChannel.Compare);
            return channelList;
        }
        public static AAChannelInfo GetChannelInfo(AAChannel ch, RadioNetwork network)
        {
            var response = GetResponse(network.ChannelURL + ch.id); 
            if (string.IsNullOrEmpty(response))
            {
                Log.Debug("    Channel info not found for channel ID {0}", ch.id);
                return null;
            }
            AAChannelInfo info = js.Deserialize<AAChannelInfo>(response);
            info.ParentNetwork = network;
            return info;
        }

        public static void ProcessNetwork(RadioNetwork network)
        {
            var wc = new WebClient();
            var channelList = new List<AAChannel>();

            Log.Debug("MyStreamRadio: Getting info for network {0}", network.Name);
            
            if (!Directory.Exists(network.MainFolder))
                Directory.CreateDirectory(Path.GetDirectoryName(network.MainFolder));
            if (!Directory.Exists(network.ImageFolder))
                Directory.CreateDirectory(Path.GetDirectoryName(network.ImageFolder));
            if (!Directory.Exists(network.BannerFolder))
                Directory.CreateDirectory(Path.GetDirectoryName(network.BannerFolder));

            channelList.AddRange(js.Deserialize<AAChannel[]>(GetResponse(network.ChannelListURL)));
            channelList.Sort(AAChannel.Compare);
            foreach (var channel in channelList)
            {
                Log.Debug("\n  Name: ");
                Log.Debug(channel.name);
                Log.Debug(", ID: {0}", channel.id);
                AAChannelInfo info = GetChannelInfo(channel, network);
                var localAssetFileName = network.ImageFolder + network.Prefix + channel.name + Path.GetExtension(info.asset_url);
                if (!File.Exists(localAssetFileName) || (File.GetLastWriteTime(localAssetFileName) < info.updated_at))
                {
                    try
                    {
                        wc.DownloadFile(@"http:" + info.asset_url, localAssetFileName);
                        Log.Debug("    logo updated");
                    }
                    catch (Exception e)
                    {
                        Log.Debug("    couldn't download image with id {0}: {1}", channel.id, e.Message);
                    }
                }
                else
                {
                    Log.Debug("    skipped old existing logo");
                }
                var localBannerFileName =network.BannerFolder + network.Prefix + channel.name + Path.GetExtension(info.banner_url);
                if (!File.Exists(localBannerFileName) || (File.GetLastWriteTime(localBannerFileName) < info.updated_at))
                {
                    if (info.banner_url == null)
                    {
                        Log.Debug("    banner not defined");
                    }
                    else try
                        {
                            wc.DownloadFile(@"http:" + info.banner_url, localBannerFileName);
                            Log.Debug("    banner updated");
                        }
                        catch (Exception e)
                        {
                            Log.Debug("    couldn't download banner with id {0}: {1}", channel.id, e.Message);
                        }
                }
            }
            Log.Debug("\nCompleted list with {0} channels.", channelList.Count);
        }


        static string GetResponse(string request)
        {
            var wc = new WebClient();
            wc.Headers.Add("Content-type: application/json");
            wc.Headers.Add("Accept: application/json");
            string response = string.Empty;
            try
            {
                response = wc.DownloadString(request);
            }
            catch (Exception e)
            {
                Log.Debug("Error retrieving data from server: {0}", e.Message);
            }
            wc.Dispose();
            return response;
        }





        public class AANetwork
        {
            public DateTime created_at;
            public string description;
            public int id;
            public string key;
            public string name;
            public DateTime updated_at;
            public string url;
            public string listen_url;
            public string service_key;
            /*{"created_at":"2010-03-16T18:02:42-04:00"
        "description":null
        "id":1
        "key":"di"
        "name":"Digitally Imported"
        "updated_at":"2014-03-13T19:36:19-04:00"
        "url":"http:\/\/www.di.fm"
        "listen_url":"http:\/\/listen.di.fm"
        "service_key":"di-premium"
        }*/
        }

        public class RadioNetwork
        {
            public string Name;
            public string Key;
            public string ListenURL;
            public string ChannelListURL { get { return ListenURL + @"/public3"; } }
            public string ChannelURL { get { return string.Format(@"http://api.audioaddict.com/v1/{0}/channels/", Key); } }
            public string MainFolder { get { return Config.GetSubFolder(Config.Dir.Thumbs, PluginSubfolder) + Name + @"\"; } }
            public string ImageFolder { get { return Path.Combine(MainFolder, @"Images\"); } }
            public string BannerFolder { get { return Path.Combine(MainFolder, @"Banners\"); } }
            public string Prefix
            { // abbreviation for network name as prefix for images
                get
                {
                    string result;
                    switch (Key)
                    {
                        case "radiotunes":
                            result = "rt";
                            break;
                        case "jazzradio":
                            result = "jr";
                            break;
                        case "rockradio":
                            result = "rr";
                            break;
                        case "frescaradio":
                            result = "fr";
                            break;
                        default:
                            result = Key;
                            break;
                    }
                    return result + " ";
                }
            }
        }

        public enum StreamType
        {
            android_low,	//40kbps aac
            android,	//64kbps aac
            android_high,	//96kbps mp3
            android_premium_low,	//40kbps aac
            android_premium_medium,	//64kbps aac
            android_premium,	//128kbps aac
            android_premium_high,	//256kbps mp3
            public1,	//64kbps aac
            public2,	//40kbps aac
            public3,	//96kbps mp3
            premium_low,	//40kbps aac
            premium_medium,	//64kbps aac
            premium,	//128kbps aac
            premium_high	//256kbps mp3
        }
        public class Stream
        {
            public int id { get; set; }
            public string key { get; set; }
            public string name { get; set; }
            public string playlist { get; set; }

        }
        public class PLaylist
        {
        }
        public class AAChannel
        {
            public int id { get; set; }
            public string key { get; set; }
            public string name { get; set; }
            public string playlist { get; set; }
            //}
            /*
            {"id":348,
            "key":"dub",
            "name":"Dub",
            "playlist":"http:\/\/listen.di.fm\/[streamlist]\/dub.pls"
            }
            */

            public static int Compare(AAChannel ch1, AAChannel ch2)
            {
                return ch1.id - ch2.id;
            }
        }

        public class AAChannelInfo
        {
            public string ad_channels { get; set; }
            public string channel_director { get; set; }
            public DateTime created_at { get; set; }
            public string description_long { get; set; }
            public string description_short { get; set; }
            public int? forum_id { get; set; }
            public int id { get; set; }
            public string key { get; set; }
            public string name { get; set; }
            public int? network_id { get; set; }
            public int? old_id { get; set; }
            public int? premium_id { get; set; }
            public int? tracklist_server_id { get; set; }
            public DateTime updated_at { get; set; }
            public int? asset_id { get; set; }
            public string asset_url { get; set; }
            public string banner_url { get; set; }
            public string description { get; set; }
            public AASimilarChannels[] similar_channels { get; set; }
            public AAImages images { get; set; }
            public string LocalImage
            {
                get { return (string.IsNullOrEmpty(asset_url) ? "" : ParentNetwork.ImageFolder + ParentNetwork.Prefix + name + Path.GetExtension(asset_url)); }

            }
            public RadioNetwork ParentNetwork { get; set; }
        }

        public class AASimilarChannels
        {
            public int id { get; set; }
            public int similar_channel_id { get; set; }
        }

        public class AAImages
        {
            private string def;

            public string Default
            {
                get { return def; }
                set { def = (value == null) ? null : value.Replace("{?size,height,width,quality}", ""); }
            }

            private string hor_b;

            public string horizontal_banner
            {
                get { return hor_b; }
                set { hor_b = (value == null) ? null : value.Replace("{?size,height,width,quality}", ""); }
            }

            /*
            {"ad_channels":"8554477917, electronic_music, 8614582190",
            "channel_director":"Entranced",
            "created_at":"2010-03-16T18:02:42-04:00",
            "description_long":"",
            "description_short":"Emotive high energy dance music which embraces melodies, vocals and a true journey of dance music songwriting.",
            "forum_id":5,
            "id":1,
            "key":"trance",
            "name":"Trance",
            "network_id":1,
            "old_id":1,
            "premium_id":0,
            "tracklist_server_id":25623,
            "updated_at":"2015-02-17T14:56:41-05:00",
            "asset_id":1,
            "asset_url":"\/\/static.audioaddict.com\/befc1043f0a216128f8570d3664856f7.png",
            "banner_url":"\/\/static.audioaddict.com\/7\/7\/9\/6\/8\/6\/7796862185adb0e0447d31d01c02c2c1.jpg",
            "description":"Emotive high energy dance music which embraces melodies, vocals and a true journey of dance music songwriting.",
            "similar_channels":[{"id":159,"similar_channel_id":2},
                                {"id":160,"similar_channel_id":90},
                                {"id":186,"similar_channel_id":175}],
            "images":{  "default":"\/\/api.audioaddict.com\/v1\/assets\/image\/befc1043f0a216128f8570d3664856f7.png{?size,height,width,quality}",
                        "horizontal_banner":"\/\/api.audioaddict.com\/v1\/assets\/image\/7796862185adb0e0447d31d01c02c2c1.jpg{?size,height,width,quality}"}
                    }
            }
            */
        }

    }
}