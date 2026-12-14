using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using static SMM_D4TA_EDITOR.FORM_SMM1_DownloadLevel;
using static SMM_D4TA_EDITOR.SMM1FileFormats;

namespace SMM_D4TA_EDITOR
{
    //Why does searching for the individual level has more data? I was searching for the WR and you have to open the level first
    public class MODEL_PretendoLevelDownloader : ILevelDownloader
    {
        public string Url => null;
        public int LevelId => levelid;
        public string Creator => pnid;
        public string CreatorMiiData => null;

        public int levelid { get; set; }
        public string levelcode { get; set; }
        public string name { get; set; }
        public int creation { get; set; }
        public int ownerid { get; set; }
        public int autoscroll { get; set; }
        public int theme { get; set; }
        public int subtheme { get; set; }
        public string gamestyle { get; set; }
        public int objcount { get; set; }
        public int subobjcount { get; set; }
        public int timelimit { get; set; }
        public int stars { get; set; }
        public int first_clear_time { get; set; } //Individual search and not sure about what is this
        public int best_clear_time { get; set; } //Individual search and not sure about what is this
        public int best_clear_score { get; set; } //Individual search, this is the WR
        public int attempts { get; set; }
        public int clears { get; set; }
        public int failures { get; set; }
        public int user_plays { get; set; }
        public string thumb { get; set; } //Individual search
        public string preview { get; set; } //Individual search
        public int last_updated { get; set; }
        public int deleted { get; set; } //Individual search
        public string pnid { get; set; }
        public string owner_name { get; set; }
        public string first_clear_pid { get; set; }
        public string first_clear_pnid { get; set; }
        public string first_clear_name { get; set; }
        public string best_clear_pid { get; set; }
        public string best_clear_pnid { get; set; }
        public string best_clear_name { get; set; }
        public string clear_rate { get; set; }
    }

    //https://smm.pretendo.zip/api/course/0000000
    //https://smm.pretendo.zip/api/course/search/0?sort=random
    public class CONTROLLER_PretendoLevelDownloader
    {
        const string API_PretendoLevelDownloader = "https://smm.pretendo.zip/api/course/";
        const string API_PretendoLevelDownloaderPing = "https://smm.pretendo.zip/api/curcommit/";
        const string API_EndpointPretendoSearchLevels = "search/";
        const string API_EndpointPretendoSearchRandom = "sort=random";
        const string API_EndpointPretendoAsc = "-asc";
        const string API_EndpointPretendoDesc = "-desc";
        const string API_EndpointPretendoUploadDate = "sort=upload";
        const string API_EndpointPretendoAmountStars = "sort=star";
        const string API_EndpointPretendoOverworldObjCount = "sort=obj";
        const string API_EndpointPretendoSubworldObjCount = "sort=subobj";

        private HttpClient client;
        public CONTROLLER_PretendoLevelDownloader()
        {
            client = new HttpClient();
        }

        public async Task<string> IsAPIWorking()
        {
            HttpResponseMessage response = await client.GetAsync(API_PretendoLevelDownloaderPing);

            if (response.IsSuccessStatusCode)
            {
                string statusTrue = LanguageManager.Get("FORM_LevelDownloader", "API_StatusTrue");
                return statusTrue;
            }

            else
            {
                string statusFalse = LanguageManager.Get("FORM_LevelDownloader", "API_StatusFalse");
                return statusFalse;
            }
        }

        public async Task<List<MODEL_PretendoLevelDownloader>> PRETENDO_GetRandomLevel()
        {
            try
            {
                HttpResponseMessage response = await client.GetAsync(API_PretendoLevelDownloader + API_EndpointPretendoSearchLevels + "0?" + API_EndpointPretendoSearchRandom);
                response.EnsureSuccessStatusCode();

                string responseJson = await response.Content.ReadAsStringAsync();

                if (responseJson.TrimStart().StartsWith("{"))
                {
                    return new List<MODEL_PretendoLevelDownloader>(); //Empty list
                }
                else
                {
                    return JsonConvert.DeserializeObject<List<MODEL_PretendoLevelDownloader>>(responseJson);
                }
            }
            catch(Exception)
            {
                return null;
            }
        }

        public async Task<string> GetPretendoFileName(ILevelDownloader level) //I wonder if should I create a function because I'm doing the same at LevelDownloaderSMM1.cs
        {
            string downloadUrl = $"https://smm.pretendo.zip/course/{level.LevelId}/download";

            var request = new HttpRequestMessage(HttpMethod.Head, downloadUrl);
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();
            
            string fileName = response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName;
            if (string.IsNullOrWhiteSpace(fileName)) fileName = $"{level.LevelId}.zip"; //If there's no suggested FileName
            return Path.GetFileName(fileName.Trim('"'));
            
        }

        public async Task DownloadLevelPretendo(ILevelDownloader level, string outputPath)
        {
            string downloadUrl = $"https://smm.pretendo.zip/course/{level.LevelId}/download";

            var response = await client.GetAsync(downloadUrl);
            response.EnsureSuccessStatusCode();

            //1. Download Pretendo level
            byte[] fileBytes = await response.Content.ReadAsByteArrayAsync();

            //2. Save Pretendo level
            File.WriteAllBytes(outputPath, fileBytes);
        }
    }
}
