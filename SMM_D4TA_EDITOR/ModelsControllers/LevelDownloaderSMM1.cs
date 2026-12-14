using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static SMM_D4TA_EDITOR.FORM_SMM1_DownloadLevel;
using static SMM_D4TA_EDITOR.SMM1FileFormats;

namespace SMM_D4TA_EDITOR
{
    public class MODEL_LevelDownloaderSMM1 : ILevelDownloader
    {
        public string Url => url;
        public int LevelId => levelid;
        public string Creator => creator;
        public string CreatorMiiData => creator_mii_data;

        public string url { get; set; }
        public string name { get; set; }
        public string creator { get; set; }
        public int levelid { get; set; }
        public int creatorid { get; set; }
        public int clears { get; set; }
        public int failures { get; set; }
        public int total_attempts { get; set; }
        public double clearrate { get; set; }
        public DateTime uploadTime { get; set; }
        public string world_record_ms { get; set; } //Sometimes the API throws "null" here, but Int32 doesn't knows what is "null"
        public string world_record_holder_nnid { get; set; }
        public string world_record_best_time_player_mii_data { get; set; }
        public string creator_mii_data { get; set; }
        public uint downloads { get; set; }
        public uint stars { get; set; }
    }

    public class ERROR_LevelDownloaderSMM1
    {
        public string error { get; set; }
    }

    public class CONTROLLER_LevelDownloaderSMM1
    {
        const string API_LevelDownloaderSMM1 = "https://api.bobac-analytics.com/smm1/";
        const string API_EndpointSearchRandom = "searchRandomLevels/";
        const string API_EndpointSearchLevels = "searchLevels/";

        private HttpClient client;
        public CONTROLLER_LevelDownloaderSMM1()
        {
            client = new HttpClient();
        }

        public async Task<string> IsAPIWorking()
        {
            HttpResponseMessage response = await client.GetAsync(API_LevelDownloaderSMM1 + "ping");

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

        public async Task<List<MODEL_LevelDownloaderSMM1>> SMM1_GetRandomLevel()
        {
            Random rnd = new Random();
            int randomNum = rnd.Next(1, 18118278);

            try
            {
                HttpResponseMessage response = await client.GetAsync(API_LevelDownloaderSMM1 + API_EndpointSearchRandom + randomNum);
                response.EnsureSuccessStatusCode();

                string responseJson = await response.Content.ReadAsStringAsync();

                if (responseJson.TrimStart().StartsWith("{"))
                {
                    return new List<MODEL_LevelDownloaderSMM1>(); //Empty list
                }
                else
                {
                    return JsonConvert.DeserializeObject<List<MODEL_LevelDownloaderSMM1>>(responseJson);
                }
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task<List<MODEL_LevelDownloaderSMM1>> SMM1_GetLevels(string LvlTxtSearch, byte pageNUM, byte coursename, byte courseid, byte creatorname, byte creatorid, byte searchexact)
        {
            try
            {
                HttpResponseMessage response = await client.GetAsync(API_LevelDownloaderSMM1 + API_EndpointSearchLevels + LvlTxtSearch + $"/{pageNUM}?coursename={coursename}&courseid={courseid}&creatorname={creatorname}&creatorid={creatorid}&searchexact={searchexact}");
                response.EnsureSuccessStatusCode();

                string responseJson = await response.Content.ReadAsStringAsync();

                return JsonConvert.DeserializeObject<List<MODEL_LevelDownloaderSMM1>>(responseJson);
            }
            catch (Exception)
            {
                return null;
            }
        }

        public async Task<string> GetArchiveTimestamp(string SMM1_LvlObjUrl)
        {
            string encodedUrl = Uri.EscapeDataString(SMM1_LvlObjUrl); //uri stuff is just in case to avoid errors from spaces/symbols
            string waybackURL = $"https://web.archive.org/__wb/sparkline?output=json&url={encodedUrl}&collection=web";

            var request = new HttpRequestMessage(HttpMethod.Get, waybackURL);

            request.Headers.Add("User-Agent", "Mozilla/5.0");
            request.Headers.Add("Accept", "*/*");
            request.Headers.Add("Referer", $"https://web.archive.org/web/*/{SMM1_LvlObjUrl}");
            request.Headers.Add("Cache-Control", "no-cache");

            var response = await client.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                return null;

            string json = await response.Content.ReadAsStringAsync();

            dynamic data = JsonConvert.DeserializeObject(json);

            return data?.first_ts;
        }

        public List<byte[]> SplitAshFile(byte[] data)
        {
            byte[] separator = new byte[] { 0x41, 0x53, 0x48, 0x30 }; // "ASH0"

            List<byte[]> parts = new List<byte[]>();

            int lastIndex = 0;

            while (true)
            {
                int index = FindPattern(data, separator, lastIndex);
                if (index == -1)
                    break;

                int nextIndex = FindPattern(data, separator, index + separator.Length);
                if (nextIndex == -1)
                    nextIndex = data.Length;

                int length = nextIndex - index;

                byte[] part = new byte[length];
                Array.Copy(data, index, part, 0, length);

                parts.Add(part);

                lastIndex = nextIndex;
            }

            return parts;
        }

        private int FindPattern(byte[] data, byte[] pattern, int startIndex)
        {
            for (int i = startIndex; i <= data.Length - pattern.Length; i++)
            {
                bool match = true;

                for (int j = 0; j < pattern.Length; j++)
                {
                    if (data[i + j] != pattern[j])
                    {
                        match = false;
                        break;
                    }
                }

                if (match)
                    return i;
            }

            return -1;
        }

        public async Task<string> GetWebArchiveFileName(ILevelDownloader level) //I wonder if should I create a function because I'm doing the same at PretendoLevelDownloaderSMM1.cs
        {
            string timestamp = await GetArchiveTimestamp(level.Url);

            string archiveUrl = $"https://web.archive.org/web/{timestamp}if_/{level.Url}";

            var request = new HttpRequestMessage(HttpMethod.Head, archiveUrl);
            var response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();

            string fileName = response.Content.Headers.ContentDisposition?.FileNameStar ?? response.Content.Headers.ContentDisposition?.FileName;
            if (string.IsNullOrWhiteSpace(fileName)) fileName = $"{level.LevelId}"; //If there's no suggested FileName
            return Path.GetFileName(fileName.Trim('"'));

        }

        public async Task DownloadLevelWebArchive(ILevelDownloader level, string outputPath, bool DecompressASH0)
        {
            string timestamp = await GetArchiveTimestamp(level.Url);

            if (string.IsNullOrEmpty(timestamp))
            {
                string text = LanguageManager.Get("FORM_LevelDownloader", "msgNotFound");
                MessageBox.Show(text);
                return;
            }

            string archiveUrl = $"https://web.archive.org/web/{timestamp}if_/{level.Url}";

            string fileName = Path.GetFileName(new Uri(level.Url).AbsolutePath);

            var response = await client.GetAsync(archiveUrl);
            response.EnsureSuccessStatusCode();

            //1. Download ASH0
            byte[] fileBytes = await response.Content.ReadAsByteArrayAsync();

            //2. Save
            File.WriteAllBytes(outputPath, fileBytes);

            if (DecompressASH0)
            {
                //3. Create a new directory with the same name without extension
                string folderPath = Path.Combine(
                    Path.GetDirectoryName(outputPath),
                    Path.GetFileNameWithoutExtension(outputPath)
                );

                Directory.CreateDirectory(folderPath);

                //4. SPLIT
                var parts = SplitAshFile(fileBytes);

                string[] partNamesFirst = {
                        "thumbnail0",
                        "course_data",
                        "course_data_sub",
                        "thumbnail1"
                    };

                string[] finalNames = {
                        "thumbnail0.tnl",
                        "course_data.cdt",
                        "course_data_sub.cdt",
                        "thumbnail1.tnl"
                    };

                //5. Save parts
                for (int i = 0; i < parts.Count && i < partNamesFirst.Length; i++)
                {
                    string path = Path.Combine(folderPath, partNamesFirst[i]);
                    File.WriteAllBytes(path, parts[i]);
                }

                //6. Execute ASH Extractor
                for (int i = 0; i < partNamesFirst.Length; i++)
                {
                    string inputPath = Path.Combine(folderPath, partNamesFirst[i]);

                    var process = new Process();
                    process.StartInfo.FileName = "ASH.exe";
                    process.StartInfo.Arguments = $"\"{inputPath}\"";
                    process.StartInfo.CreateNoWindow = true;
                    process.StartInfo.UseShellExecute = false;

                    process.Start();
                    process.WaitForExit();

                    string arcFile = inputPath + ".arc";

                    if (File.Exists(arcFile))
                    {
                        string finalPath = Path.Combine(folderPath, finalNames[i]);
                        File.Move(arcFile, finalPath);

                        File.Delete(inputPath);
                    }
                }

                //7. Create sound.bwv
                CreateSoundbwvFile(Path.Combine(folderPath, "sound.bwv"));

                //8. Clear status to uncleared
                string file1 = Path.Combine(folderPath, "course_data.cdt");
                string file2 = Path.Combine(folderPath, "course_data_sub.cdt");

                if (!File.Exists(file1) || !File.Exists(file2))
                {
                    string text = LanguageManager.Get("FORM_LevelDownloader", "msgCourseDataFileNotFound");
                    MessageBox.Show(text);
                    return;
                }

                byte[] fileBytes1 = File.ReadAllBytes(file1);
                byte[] fileBytes2 = File.ReadAllBytes(file2);

                //Not uploaded
                fileBytes1[UploadedCourseOffset] = 0x00;
                fileBytes2[UploadedCourseOffset] = 0x00;

                //Uncleared
                fileBytes1[ClearCheckOffset] = 0x00;
                fileBytes2[ClearCheckOffset] = 0x00;

                WriteChecksumCRC32(fileBytes1);
                WriteChecksumCRC32(fileBytes2);

                //Save and overwrites .cdt file
                File.WriteAllBytes(file1, fileBytes1);
                File.WriteAllBytes(file2, fileBytes2);

                //9. Delete original ASH0
                File.Delete(outputPath);
            }

            string caption = LanguageManager.Get("FORM_LevelDownloader", "msgLvlDownloadedSuccess");
            MessageBox.Show(caption);
        }

        //A "sound.bwv" file halways as only the first 4 bytes filled with the same thing, so I don't need a whole "sound.bwv" file to copy and paste to downloaded level
        //After writing header, this function fill with zeros skiping directly to the end
        public void CreateSoundbwvFile(string outputPath)
        {
            using (var fs = new FileStream(outputPath, FileMode.Create, FileAccess.Write))
            {
                fs.Write(new byte[] { 0x76, 0x24, 0x6A, 0xAE }, 0, 4);

                //Size of "sound.bwv" is 0xD808
                fs.SetLength(0xD808);
            }
        }
    }
}
