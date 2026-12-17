using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Policy;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static SMM_D4TA_EDITOR.FORM_SMM1_DownloadLevel;
using static SMM_D4TA_EDITOR.SMM1FileFormats;

namespace SMM_D4TA_EDITOR
{
    //Why does searching for the individual level has more data? I was searching for the WR and you have to open the level first
    public class MODEL_PretendoLevelDownloader : ILevelDownloader
    {
        public string Url => null;
        public string LevelName => name;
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
        public string first_clear_time { get; set; } //Individual search and not sure about what is this
        public string best_clear_time { get; set; } //Individual search and not sure about what is this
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
        const string API_EndpointPretendoSearchRandom = "random";
        const string API_EndpointPretendoAsc = "-asc";
        const string API_EndpointPretendoDesc = "-desc";
        const string API_EndpointPretendoUploadDate = "upload";
        const string API_EndpointPretendoAmountStars = "star";
        const string API_EndpointPretendoOverworldObjCount = "obj";
        const string API_EndpointPretendoSubworldObjCount = "subobj";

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
                HttpResponseMessage response = await client.GetAsync(API_PretendoLevelDownloader + API_EndpointPretendoSearchLevels + "0?sort=" + API_EndpointPretendoSearchRandom);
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

        //hasSubworld & hasFirstClear could be true, false or ignore
        //game could be all M1,M3,MW,WU at once, comma-separated
        //Both autoscroll & subautoscroll could be 0,1,2,3 at once, comma-separated
        public async Task<List<MODEL_PretendoLevelDownloader>> PRETENDO_GetLevels(string LvlTxtSearch, string OwnerTxtSearch, string PNIDtxtSearch,
        string OwnerPIdTxtSearch, byte pageNUM, string uploadMin, string uploadMax, string starsMin, string starsMax, string clearsMin, string clearsMax,
        string objMin, string objMax, string hasSubworld, string sortType, string ascOrDesc, string gameStyle, string scroll, string subScroll, string hasFirstClear)
        {
            try
            {
                HttpResponseMessage response = await client.GetAsync(API_PretendoLevelDownloader + API_EndpointPretendoSearchLevels + pageNUM +
                "?seed=0&query=" + LvlTxtSearch + "&ownername=" + OwnerTxtSearch  + "&pnid=" + PNIDtxtSearch + "&ownerpid=" + OwnerPIdTxtSearch + "&uploadmin=" + uploadMin + "&uploadmax=" + uploadMax +
                "&minstars=" + starsMin  + "&maxstars=" + starsMax + "&minclear=" + clearsMin + "&maxclear=" + clearsMax + "&minobj=" + objMin + "&maxobj=" + objMax +
                "&hasSubworld=" + hasSubworld + "&sort=" + sortType + ascOrDesc + "&game=" + gameStyle + "&autoscroll=" + scroll + "&subautoscroll=" + subScroll + "&hasFirstClear=" + hasFirstClear);
                response.EnsureSuccessStatusCode();

                string responseJson = await response.Content.ReadAsStringAsync();

                return JsonConvert.DeserializeObject<List<MODEL_PretendoLevelDownloader>>(responseJson);
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task<List<MODEL_PretendoLevelDownloader>> PRETENDO_GetLevelByID(string IDtxtSearch)
        {
            try
            {
                HttpResponseMessage response = await client.GetAsync(API_PretendoLevelDownloader + IDtxtSearch);
                response.EnsureSuccessStatusCode();

                string responseJson = "[" + await response.Content.ReadAsStringAsync() + "]"; //Using the "[" & "]" brackets I can display the level because the json starts with "{"
                
                return JsonConvert.DeserializeObject<List<MODEL_PretendoLevelDownloader>>(responseJson);
                
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task DownloadLevelPretendo(ILevelDownloader level, string outputPath, bool decompressZip)
        {
            string downloadUrl = $"https://smm.pretendo.zip/course/{level.LevelId}/download";

            using (var response = await client.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead))
            {
                response.EnsureSuccessStatusCode();

                //1. Download Pretendo level
                byte[] fileBytes = await response.Content.ReadAsByteArrayAsync();

                //2. Save Pretendo level
                File.WriteAllBytes(outputPath, fileBytes);

                if (decompressZip) {
                    //3. Create a new directory with the same name without extension
                    string folderPath = Path.Combine(
                        Path.GetDirectoryName(outputPath),
                        Path.GetFileNameWithoutExtension(outputPath)
                    );

                    Directory.CreateDirectory(folderPath);

                    //4. Unzip file
                    ZipFile.ExtractToDirectory(outputPath, folderPath);

                    //5. Create sound.bwv
                    CreateSoundbwvFile(Path.Combine(folderPath, "sound.bwv"));

                    //6. Delete original .zip
                    File.Delete(outputPath);
                }

                string caption = LanguageManager.Get("FORM_LevelDownloader", "msgLvlDownloadedSuccess");
                MessageBox.Show(caption);
            }
        }
    }
}