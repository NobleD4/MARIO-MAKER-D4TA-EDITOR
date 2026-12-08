using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using static SMM_D4TA_EDITOR.SMM1FileFormats;

namespace SMM_D4TA_EDITOR
{
    public class MODEL_PretendoLevelDownloader
    {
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
        public int first_clear_time { get; set; }
        public int best_clear_time { get; set; }
        public int best_clear_score { get; set; }
        public int attempts { get; set; }
        public int clears { get; set; }
        public int failures { get; set; }
        public int user_plays { get; set; }
        public string thumb { get; set; }
        public string preview { get; set; }
        public int last_updated { get; set; }
        public int deleted { get; set; }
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
    }
}
