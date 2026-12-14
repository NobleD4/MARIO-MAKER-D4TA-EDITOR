using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace SMM_D4TA_EDITOR
{
    public class MODEL_MiiData
    {
        public string data { get; set; }
        public MODEL_MiiDataImages images { get; set; }
        public string name { get; set; }
        public int pid { get; set; }
        public string studio_url_data { get; set; }
        public string user_id { get; set; }

    }

    public class MODEL_MiiDataImages
    {
        public DateTime last_modified { get; set; }

    }

    public class CONTROLLER_MiiData
    {
        const string API_SMM1_Mii = "https://mii-unsecure.ariankordi.net/";
        private HttpClient client;
        public CONTROLLER_MiiData()
        {
            client = new HttpClient();
        }

        public async Task<string> IsAPIWorking()
        {
            HttpResponseMessage response = await client.GetAsync(API_SMM1_Mii + "jobs");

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

        //isPretendo: 0 = Nintendo Network, 1 = Pretendo Network
        public async Task<MODEL_MiiData> GetMiiDataFromLevel(byte isPretendo, string NNID) //string could be NNID or PNID, idk how to call that variable
        {
            var request = new HttpRequestMessage(HttpMethod.Get, API_SMM1_Mii + "mii_data/" + NNID + $"?api_id={isPretendo}");

            var response = await client.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return null;

            string responseJson = await response.Content.ReadAsStringAsync();

            return JsonConvert.DeserializeObject<MODEL_MiiData>(responseJson);
        }
    }
}
