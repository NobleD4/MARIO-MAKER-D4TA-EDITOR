using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using static SMM_D4TA_EDITOR.SMM1FileFormats;
using static SMM_D4TA_EDITOR.SMM2FileFormats;

namespace SMM_D4TA_EDITOR
{
    public partial class FORM_SMM1_DownloadLevel : BaseForm
    {
        public FORM_SMM1_DownloadLevel()
        {
            InitializeComponent();
            ControllerLevelDownloaderSMM1 = new CONTROLLER_LevelDownloaderSMM1();
            ControllerMiiData = new CONTROLLER_MiiData();
            ControllerPretendoLevelDownloader = new CONTROLLER_PretendoLevelDownloader();
        }

        private CONTROLLER_LevelDownloaderSMM1 ControllerLevelDownloaderSMM1;
        private CONTROLLER_MiiData ControllerMiiData;
        private CONTROLLER_PretendoLevelDownloader ControllerPretendoLevelDownloader;

        byte SearchPageNUM = 1;
        byte isPretendo = 0;

        private async void FORM_SMM1_DownloadLevel_Load(object sender, EventArgs e)
        {
            LanguageManager.ApplyToContainer(this, "FORM_LevelDownloader");
            ComboBox_ServerSearch.Items.AddRange(LanguageManager.GetList("ComboBox_Server").ToArray());
            Activate();

            ComboBox_ServerSearch.SelectedIndex = 0;
            ComboBox_FilterSearch.SelectedIndex = 0;

            TB_DisplayPage.Text = SearchPageNUM.ToString();

            CHECK_DecompressASH0.Checked = true;
            CHECK_DownloadMii.Checked = true;

            string isMiiAPIworking = await ControllerMiiData.IsAPIWorking();
            LABEL_IsMiiAPIWorking.Text = isMiiAPIworking;
        }


        private async void ComboBox_ServerSearch_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (ComboBox_ServerSearch.SelectedIndex == 0)
            {
                isPretendo = 0;
                ComboBox_FilterSearch.Items.Clear();
                ComboBox_FilterSearch.Items.AddRange(LanguageManager.GetList("ComboBox_SMM1Filter").ToArray());
                ComboBox_FilterSearch.SelectedIndex = 0;
                string isAPIworking = await ControllerLevelDownloaderSMM1.IsAPIWorking();
                LABEL_IsLevelAPIWorking.Text = isAPIworking;
            }
            else
            {
                isPretendo = 1;
                ComboBox_FilterSearch.Items.Clear();
                ComboBox_FilterSearch.Items.AddRange(LanguageManager.GetList("ComboBox_PretendoFilter").ToArray());
                ComboBox_FilterSearch.SelectedIndex = 0;
                string isAPIworking = await ControllerPretendoLevelDownloader.IsAPIWorking();
                LABEL_IsLevelAPIWorking.Text = isAPIworking;
            }
        }

        public async Task DownloadMiiForLevel(int levelid, string MiiBase64, string outputPath)
        {
            byte[] MiiBytes = Convert.FromBase64String(MiiBase64);

            string levelidHex = levelid.ToString("X12");
            byte[] levelidBytes = Enumerable.Range(0, levelidHex.Length).Where(x => x % 2 == 0)
            .Select(x => Convert.ToByte(levelidHex.Substring(x, 2), 16)).ToArray();

            string file1 = Path.Combine(outputPath, "course_data.cdt");
            string file2 = Path.Combine(outputPath, "course_data_sub.cdt");

            if (!File.Exists(file1) || !File.Exists(file2))
            {
                string text = LanguageManager.Get("FORM_LevelDownloader", "msgCourseDataFileNotFound");
                MessageBox.Show(text);
                return;
            }

            byte[] fileBytes = File.ReadAllBytes(file1);
            byte[] fileBytes2 = File.ReadAllBytes(file2);

            fileBytes[CourseIDsuffixStartOffset] = levelidBytes[0];
            fileBytes[0x1B] = levelidBytes[1];
            fileBytes[0x1C] = levelidBytes[2];
            fileBytes[0x1D] = levelidBytes[3];
            fileBytes[0x1E] = levelidBytes[4];
            fileBytes[0x1F] = levelidBytes[5];

            fileBytes2[CourseIDsuffixStartOffset] = levelidBytes[0];
            fileBytes2[0x1B] = levelidBytes[1];
            fileBytes2[0x1C] = levelidBytes[2];
            fileBytes2[0x1D] = levelidBytes[3];
            fileBytes2[0x1E] = levelidBytes[4];
            fileBytes2[0x1F] = levelidBytes[5];

            //Downloaded status 01
            fileBytes[DownloadedCourseOffset] = 0x01;
            fileBytes2[DownloadedCourseOffset] = 0x01;

            //Add Mii bytes to the file
            Array.Copy(MiiBytes, 0, fileBytes, CourseMiiOffset, CourseMiiSize);
            Array.Copy(MiiBytes, 0, fileBytes2, CourseMiiOffset, CourseMiiSize);

            WriteChecksumCRC32(fileBytes);
            WriteChecksumCRC32(fileBytes2);

            //Save and overwrites .cdt file
            File.WriteAllBytes(file1, fileBytes);
            File.WriteAllBytes(file2, fileBytes2);
        }

        private async void SMM1_GetRndLvl()
        {
            var levels = await ControllerLevelDownloaderSMM1.SMM1_GetRandomLevel();

            if (levels == null || levels.Count == 0)
            {
                string text = LanguageManager.Get("FORM_LevelDownloader", "msgNotFound");
                MessageBox.Show(text);
                return;
            }

            if(DataGridView_LevelResults.Rows.Count <= 0) InitializeSMM1LevelResultsGrid();

            foreach (var level in levels)
            {
                int rowIndex = DataGridView_LevelResults.Rows.Add(
                    isNBD4Profile(level.creator),
                    level.name,
                    level.stars,
                    isNBD4Profile(level.world_record_holder_nnid) + " " + ConvertMillisecondsToMinutes(level.world_record_ms),
                    (level.clearrate * 100).ToString("F4") + "%" + " " + level.clears + "/" + level.total_attempts,
                    FormatCourseID(level.levelid),
                    level.creatorid
                );
                DataGridView_LevelResults.Rows[rowIndex].Tag = level;
            }
        }

        public static string isNBD4Profile(string creator) //Extremely important function, one of the main reasons I made my own level downloader
        {
            if (creator == "D4Pro10") return "NobleD4";
            else return creator;
        }

        private async void PRETENDO_GetRndLvl()
        {
            var levels = await ControllerPretendoLevelDownloader.PRETENDO_GetRandomLevel();

            if (levels == null || levels.Count == 0)
            {
                string text = LanguageManager.Get("FORM_LevelDownloader", "msgNotFound");
                MessageBox.Show(text);
                return;
            }

            if (DataGridView_LevelResults.Rows.Count <= 0) InitializeSMM1LevelResultsGrid();

            foreach (var level in levels)
            {
                int rowIndex = DataGridView_LevelResults.Rows.Add(
                    level.pnid,
                    level.name,
                    level.stars,
                    level.best_clear_pnid,
                    level.clear_rate + "%" + " " + level.clears + "/" + level.attempts,
                    FormatCourseID(level.levelid),
                    level.ownerid
                );
                DataGridView_LevelResults.Rows[rowIndex].Tag = level;
            }
        }

        public void CopyID()
        {
            if (DataGridView_LevelResults.SelectedRows.Count > 0)
            {
                var selectedRow = DataGridView_LevelResults.SelectedRows[0];
                string textToCopy = selectedRow.Cells["LevelID"].Value.ToString();

                Thread thread = new Thread(() => Clipboard.SetText(textToCopy));
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
                thread.Join();
            }
        }

        private async void SMM1_GetLvlsSearch(string SMM1_LvlTxtSearch, byte pageNUM, byte coursename, byte courseid, byte creatorname, byte creatorid, byte searchexact)
        {
            if (courseid == 1 && !SMM1_LvlTxtSearch.All(char.IsDigit))
            {
                SMM1_LvlTxtSearch = SMM1_LvlTxtSearch.Replace("%20", ""); //I'm using this instead of trim because gets into this function after uri escape data
                SMM1_LvlTxtSearch = SMM1_LvlTxtSearch.Replace("-", ""); //Searching works by using numbers, so it's necessary remove the "-" before converting

                if (SMM1_LvlTxtSearch.Length >= 16) //First 4 digits of a SMM1 ID doesn't matters for searching
                SMM1_LvlTxtSearch = SMM1_LvlTxtSearch.Substring(SMM1_LvlTxtSearch.Length - 12);
                
                if(!SMM1_LvlTxtSearch.All(char.IsDigit))
                SMM1_LvlTxtSearch = Convert.ToInt32(SMM1_LvlTxtSearch, 16).ToString();
            }

            var levels = await ControllerLevelDownloaderSMM1.SMM1_GetLevels(SMM1_LvlTxtSearch, pageNUM, coursename, courseid, creatorname, creatorid, searchexact);

            if (levels == null || levels.Count == 0)
            {
                string text = LanguageManager.Get("FORM_LevelDownloader", "msgNotFound");
                MessageBox.Show(text);
                return;
            }
            
            foreach (var level in levels)
            {
                int rowIndex = DataGridView_LevelResults.Rows.Add(
                    isNBD4Profile(level.creator),
                    level.name,
                    level.stars,
                    isNBD4Profile(level.world_record_holder_nnid) + " " + ConvertMillisecondsToMinutes(level.world_record_ms),
                    (level.clearrate * 100).ToString("F4") + "%" + " " + level.clears + "/" + level.total_attempts,
                    FormatCourseID(level.levelid),
                    level.creatorid
                );

                DataGridView_LevelResults.Rows[rowIndex].Tag = level;
            }
        }

        private async void PRETENDO_GetLvlsSearch(string SMM1_LvlTxtSearch, byte pageNUM, byte coursename, byte courseid, byte creatorname, byte creatorid)
        {
            if (courseid == 1 && !SMM1_LvlTxtSearch.All(char.IsDigit))
            {
                SMM1_LvlTxtSearch = SMM1_LvlTxtSearch.Replace("%20", "");
                SMM1_LvlTxtSearch = SMM1_LvlTxtSearch.Replace("-", "");

                if (SMM1_LvlTxtSearch.Length >= 16) //First 4 digits of a SMM1 ID doesn't matters for searching
                SMM1_LvlTxtSearch = SMM1_LvlTxtSearch.Substring(SMM1_LvlTxtSearch.Length - 12);

                if (!SMM1_LvlTxtSearch.All(char.IsDigit))
                SMM1_LvlTxtSearch = Convert.ToInt32(SMM1_LvlTxtSearch, 16).ToString();
            }

            dynamic levels;

            if (coursename == 1)
            {
                levels = await ControllerPretendoLevelDownloader.PRETENDO_GetLevels(SMM1_LvlTxtSearch, null, null, null, pageNUM, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null);
            }
            else if (courseid == 1)
            {
                levels = await ControllerPretendoLevelDownloader.PRETENDO_GetLevelByID(SMM1_LvlTxtSearch);
                if (DataGridView_LevelResults.Rows.Count <= 0) InitializeSMM1LevelResultsGrid();
            }
            else if (creatorname == 1)
            {
                levels = await ControllerPretendoLevelDownloader.PRETENDO_GetLevels(null, null, SMM1_LvlTxtSearch, null, pageNUM, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null);
            }
            else if (creatorid == 1)
            {
                levels = await ControllerPretendoLevelDownloader.PRETENDO_GetLevels(null, null, null, SMM1_LvlTxtSearch, pageNUM, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null);
            }
            else
            {
                levels = await ControllerPretendoLevelDownloader.PRETENDO_GetLevels(SMM1_LvlTxtSearch, null, null, null, pageNUM, null, null, null, null, null, null, null, null, null, null, null, null, null, null, null);
            }

            if (levels == null || levels.Count == 0)
            {
                string text = LanguageManager.Get("FORM_LevelDownloader", "msgNotFound");
                MessageBox.Show(text);
                return;
            }

            foreach (var level in levels)
            {
                int rowIndex = DataGridView_LevelResults.Rows.Add(
                    level.pnid,
                    level.name,
                    level.stars,
                    level.best_clear_pnid,
                    level.clear_rate + "%" + " " + level.clears + "/" + level.attempts,
                    FormatCourseID(level.levelid),
                    level.ownerid
                );

                DataGridView_LevelResults.Rows[rowIndex].Tag = level;
            }
        }

        private void BUTTON_SearchRandom_Click(object sender, EventArgs e)
        {
            if (ComboBox_ServerSearch.SelectedIndex == 0)
            {
                SMM1_GetRndLvl();
            }
            else
            {
                PRETENDO_GetRndLvl();
            }
        }

        private void BUTTON_PreviousPage_Click(object sender, EventArgs e)
        {
            SearchPageNUM--;
            SearchSMM1Levels();
            TB_DisplayPage.Text = SearchPageNUM.ToString();
        }

        private void BUTTON_NextPage_Click(object sender, EventArgs e)
        {
            SearchPageNUM++;
            SearchSMM1Levels();
            TB_DisplayPage.Text = SearchPageNUM.ToString();
        }

        public void SearchSMM1Levels()
        {
            InitializeSMM1LevelResultsGrid();
            DataGridView_LevelResults.Rows.Clear();

            if (ComboBox_ServerSearch.SelectedIndex == 0)
            {
                if (ComboBox_FilterSearch.SelectedIndex == 0)
                {
                    SMM1_GetLvlsSearch(Uri.EscapeDataString(TB_LevelSearch.Text), SearchPageNUM, 1, 0, 0, 0, 1);
                }
                else if (ComboBox_FilterSearch.SelectedIndex == 1)
                {
                    SMM1_GetLvlsSearch(Uri.EscapeDataString(TB_LevelSearch.Text), SearchPageNUM, 0, 1, 0, 0, 1);
                }
                else if (ComboBox_FilterSearch.SelectedIndex == 2)
                {
                    if (TB_LevelSearch.Text == "NobleD4")
                    {
                        SMM1_GetLvlsSearch("D4Pro10", SearchPageNUM, 0, 0, 1, 0, 1);
                    }
                    else
                    {
                        SMM1_GetLvlsSearch(Uri.EscapeDataString(TB_LevelSearch.Text), SearchPageNUM, 0, 0, 1, 0, 1);
                    }
                }
                else if (ComboBox_FilterSearch.SelectedIndex == 3)
                {
                    SMM1_GetLvlsSearch(Uri.EscapeDataString(TB_LevelSearch.Text), SearchPageNUM, 0, 0, 0, 1, 1);
                }
            }
            else
            {
                if (ComboBox_FilterSearch.SelectedIndex == 0)
                {
                    PRETENDO_GetLvlsSearch(Uri.EscapeDataString(TB_LevelSearch.Text), SearchPageNUM, 1, 0, 0, 0);
                }
                else if (ComboBox_FilterSearch.SelectedIndex == 1)
                {
                    PRETENDO_GetLvlsSearch(Uri.EscapeDataString(TB_LevelSearch.Text), SearchPageNUM, 0, 1, 0, 0);
                }
                else if (ComboBox_FilterSearch.SelectedIndex == 2)
                {
                    PRETENDO_GetLvlsSearch(Uri.EscapeDataString(TB_LevelSearch.Text), SearchPageNUM, 0, 0, 1, 0);
                }
                else if (ComboBox_FilterSearch.SelectedIndex == 3)
                {
                    PRETENDO_GetLvlsSearch(Uri.EscapeDataString(TB_LevelSearch.Text), SearchPageNUM, 0, 0, 0, 1);
                }
            }
        }

        private void InitializeSMM1LevelResultsGrid()
        {
            DataGridView_LevelResults.Columns.Clear();

            DataGridView_LevelResults.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "CreatorName",
                HeaderText = LanguageManager.Get("FORM_LevelDownloader", "DGV_LevelResultsCreatorName"),
            });

            DataGridView_LevelResults.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "LevelName",
                HeaderText = LanguageManager.Get("FORM_LevelDownloader", "DGV_LevelResultsLevelName"),
            });

            DataGridView_LevelResults.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "LevelStars",
                HeaderText = LanguageManager.Get("FORM_LevelDownloader", "DGV_LevelResultsLevelStars"),
            });

            DataGridView_LevelResults.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "WorldRecordHolder",
                HeaderText = LanguageManager.Get("FORM_LevelDownloader", "DGV_LevelResultsWorldRecordHolder"),
            });

            DataGridView_LevelResults.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "ClearRate",
                HeaderText = LanguageManager.Get("FORM_LevelDownloader", "DGV_LevelResultsClearRate"),
            });

            DataGridView_LevelResults.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "LevelID",
                HeaderText = LanguageManager.Get("FORM_LevelDownloader", "DGV_LevelResultsLevelID"),
            });

            DataGridView_LevelResults.Columns.Add(new DataGridViewTextBoxColumn()
            {
                Name = "CreatorID",
                HeaderText = LanguageManager.Get("FORM_LevelDownloader", "DGV_LevelResultsCreatorID"),
            });
        }

        private void BUTTON_Search_Click(object sender, EventArgs e)
        {
            if (isPretendo != 0) SearchPageNUM = 0;
            else SearchPageNUM = 1;
            TB_DisplayPage.Text = SearchPageNUM.ToString();
            SearchSMM1Levels();
        }

        private async void BUTTON_DownloadLevel_Click(object sender, EventArgs e)
        {
            var row = DataGridView_LevelResults.CurrentRow;

            if (row == null || row.Tag == null)
            {
                string caption = LanguageManager.Get("FORM_LevelDownloader", "msgNoSelectedRow");
                MessageBox.Show(caption);
                return;
            }

            ILevelDownloader i_level; //Interface to not duplicating the code, i_level is for "interface level", the level object that could be any of both existing models

            if (isPretendo != 0)
            {
                i_level = (MODEL_PretendoLevelDownloader)row.Tag;
            }
            else
            {
                i_level = (MODEL_LevelDownloaderSMM1)row.Tag;
            }

            if (i_level == null)
            {
                string text = LanguageManager.Get("FORM_LevelDownloader", "msgNotFound");
                MessageBox.Show(text);
                return;
            }

            //I'm not going to allow invalid chars for the suggestion
            string LevelTitle = Regex.Replace(i_level.LevelName, $"[{Regex.Escape(new string(Path.GetInvalidFileNameChars()))}]", "").Trim();
            
            if (isPretendo != 0) {
                SaveFileDialog_SMM1Level.FileName = "[" + i_level.LevelId.ToString() + "] " + LevelTitle; //This is the suggested name for the file Pretendo Network
                if (SaveFileDialog_SMM1Level.ShowDialog() != DialogResult.OK) return;
                await ControllerPretendoLevelDownloader.DownloadLevelPretendo(i_level, SaveFileDialog_SMM1Level.FileName + ".zip", CHECK_DecompressASH0.Checked); //Same thing for this extension as below
            }
            else {
                SaveFileDialog_SMM1Level.FileName = "[" + i_level.LevelId.ToString() + "] " + LevelTitle; //This is also the suggested name for the file Nintendo Network
                if (SaveFileDialog_SMM1Level.ShowDialog() != DialogResult.OK) return;
                //I added an extension to avoid errors at the part of the code which creates a folder with exactly the same name
                await ControllerLevelDownloaderSMM1.DownloadLevelWebArchive(i_level, SaveFileDialog_SMM1Level.FileName + ".tmp", CHECK_DecompressASH0.Checked);
            }

            if (CHECK_DownloadMii.Checked)
            {
                if (isPretendo != 0 || i_level.CreatorMiiData == null) //Since Level Downloader API got updated, I don't need to download the Mii data from Mii Renderer at all
                {
                    var MiiData = await ControllerMiiData.GetMiiDataFromLevel(isPretendo, i_level.Creator);
                    await DownloadMiiForLevel(i_level.LevelId, MiiData.data, SaveFileDialog_SMM1Level.FileName); //TO DO: I'm passing correctly the MiiData result from HerobrineTV API, but Convert.FromBase64String is not enough yet to get the actual 96 Bytes
                }
                else
                {
                    await DownloadMiiForLevel(i_level.LevelId, i_level.CreatorMiiData, SaveFileDialog_SMM1Level.FileName);
                }
            }
            
        }

        public interface ILevelDownloader
        {
            string Url { get; }
            string LevelName { get; }
            int LevelId { get; }
            string Creator { get; }
            string CreatorMiiData { get; }
        }

        private void BUTTON_CopyID_Click(object sender, EventArgs e)
        {
            CopyID();
        }
    }
}