using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Linq;

namespace AutomatedConfigSetter
{
    public partial class Form1 : Form
    {
        private TextBox txtConfigFileToReplacePath = null!;
        private Button btnBrowseConfigFileToReplace = null!;
        private Button btnClearConfigFileToReplace = null!; // Clear button declaration
        private ComboBox cmbEnvironment = null!;
        private Label lblConfigFileToReplace = null!;
        private Label lblEnvironment = null!;
        private Button btnApplyConfig = null!;
        private Label lblStatus = null!;
        private TextBox txtPreviewBox = null!;
        private Label lblPreview = null!;
        private Button btnRefreshConfigs = null!; // Refresh button declaration

        private Dictionary<string, string> environmentSourceFiles = new Dictionary<string, string>();

        public Form1()
        {
            InitializeComponent();
            SetupUI();
            InitializeEnvironmentSourceFiles();
            UpdateUIStateAndPreview();
        }

        private void InitializeEnvironmentSourceFiles()
        {
            environmentSourceFiles.Clear();
            cmbEnvironment.Items.Clear();

            string internalConfigsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "InternalConfigs");

            var standardEnvironments = new SortedDictionary<string, string>
            {
                {"_dev", "Dev Environment"},
                {"_qa", "QA Environment"},
                {"_uat", "UAT Environment"}
            };

            var foundEnvironmentFiles = new Dictionary<string, string>();

            if (Directory.Exists(internalConfigsPath))
            {
                string[] allFiles = Directory.GetFiles(internalConfigsPath, "*.*", SearchOption.TopDirectoryOnly);

                foreach (string filePath in allFiles)
                {
                    string fileName = Path.GetFileName(filePath);
                    string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);

                    foreach (var envMapping in standardEnvironments)
                    {
                        string suffix = envMapping.Key;
                        string friendlyDisplayName = envMapping.Value;

                        if (fileNameWithoutExtension.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                        {
                            if (!foundEnvironmentFiles.ContainsKey(friendlyDisplayName))
                            {
                                string relativePathForDict = Path.Combine("InternalConfigs", fileName);
                                foundEnvironmentFiles.Add(friendlyDisplayName, relativePathForDict);
                            }
                            break;
                        }
                    }
                }

                foreach (var envNameDisplay in standardEnvironments.Values)
                {
                    if (foundEnvironmentFiles.ContainsKey(envNameDisplay))
                    {
                        environmentSourceFiles.Add(envNameDisplay, foundEnvironmentFiles[envNameDisplay]);
                        cmbEnvironment.Items.Add(envNameDisplay);
                    }
                }

                if (cmbEnvironment.Items.Count == 0)
                {
                    lblStatus.Text = "No standard environment config files found (e.g., *_dev.*, *_qa.*) in 'InternalConfigs'.";
                    lblStatus.ForeColor = Color.OrangeRed;
                }
                else
                {
                    cmbEnvironment.SelectedIndex = 0;
                }
            }
            else
            {
                lblStatus.Text = "Warning: The 'InternalConfigs' folder was not found. Please create it in the application's directory.";
                lblStatus.ForeColor = Color.OrangeRed;
            }
        }

        private void SetupUI()
        {
            this.Text = "Automated Config Setter";
            this.Size = new Size(700, 600);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;

            // Config File to Replace controls
            lblConfigFileToReplace = new Label() { Text = "Config File to Replace:", Location = new Point(20, 20), AutoSize = true };
            this.Controls.Add(lblConfigFileToReplace);

            txtConfigFileToReplacePath = new TextBox() { Location = new Point(20, 45), Width = 500 };
            txtConfigFileToReplacePath.TextChanged += (s, e) => UpdateUIStateAndPreview();
            this.Controls.Add(txtConfigFileToReplacePath);

            btnBrowseConfigFileToReplace = new Button() { Text = "Browse...", Location = new Point(530, 45) };
            btnBrowseConfigFileToReplace.Click += btnBrowseConfigFileToReplace_Click;
            this.Controls.Add(btnBrowseConfigFileToReplace);

            // Clear Button for the browsed file path
            btnClearConfigFileToReplace = new Button() { Text = "Clear", Location = new Point(610, 45), Width = 60 };
            btnClearConfigFileToReplace.Click += btnClearConfigFileToReplace_Click;
            this.Controls.Add(btnClearConfigFileToReplace);

            // Environment Dropdown
            lblEnvironment = new Label() { Text = "Select Environment Config:", Location = new Point(20, 85), AutoSize = true };
            this.Controls.Add(lblEnvironment);
            cmbEnvironment = new ComboBox()
            {
                Location = new Point(20, 110),
                Width = 250,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbEnvironment.SelectedIndexChanged += cmbEnvironment_SelectedIndexChanged;
            this.Controls.Add(cmbEnvironment);

            // Refresh Button for InternalConfigs
            btnRefreshConfigs = new Button()
            {
                Text = "Refresh Configs",
                Location = new Point(280, 110),
                Width = 120
            };
            btnRefreshConfigs.Click += btnRefreshConfigs_Click;
            this.Controls.Add(btnRefreshConfigs);

            // Preview Box
            lblPreview = new Label() { Text = "Preview of Config File to Replace:", Location = new Point(20, 150), AutoSize = true };
            this.Controls.Add(lblPreview);
            txtPreviewBox = new TextBox()
            {
                Location = new Point(20, 175),
                Width = 650,
                Height = 300,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 9)
            };
            this.Controls.Add(txtPreviewBox);

            // Apply Button
            btnApplyConfig = new Button() { Text = "Apply Configuration", Location = new Point(20, 495), Width = 150, Height = 30, Enabled = false };
            btnApplyConfig.Click += btnApplyConfig_Click;
            this.Controls.Add(btnApplyConfig);

            // Status Label
            lblStatus = new Label() { Text = "Ready.", Location = new Point(20, 540), AutoSize = true, ForeColor = Color.Black };
            this.Controls.Add(lblStatus);
        }

        private void UpdateUIStateAndPreview()
        {
            bool filePathProvided = !string.IsNullOrWhiteSpace(txtConfigFileToReplacePath.Text);
            bool environmentSelected = cmbEnvironment.SelectedIndex != -1;

            cmbEnvironment.Enabled = filePathProvided && cmbEnvironment.Items.Count > 0;
            lblPreview.Visible = filePathProvided;
            txtPreviewBox.Visible = filePathProvided;

            btnApplyConfig.Enabled = filePathProvided && environmentSelected;

            if (filePathProvided)
            {
                string browsedFilePath = txtConfigFileToReplacePath.Text;
                if (File.Exists(browsedFilePath))
                {
                    try
                    {
                        txtPreviewBox.Text = File.ReadAllText(browsedFilePath);
                        lblStatus.Text = $"Preview loaded for '{Path.GetFileName(browsedFilePath)}'.";
                        lblStatus.ForeColor = Color.Blue;
                    }
                    catch (Exception ex)
                    {
                        txtPreviewBox.Text = $"Error reading browsed file: {ex.Message}\n(This may happen for non-text files)";
                        lblStatus.Text = $"Error loading preview: {ex.Message}";
                        lblStatus.ForeColor = Color.Red;
                    }
                }
                else
                {
                    txtPreviewBox.Text = "File does not exist. Preview unavailable.";
                    lblStatus.Text = "Browsed file does not exist.";
                    lblStatus.ForeColor = Color.OrangeRed;
                }
            }
            else
            {
                txtPreviewBox.Text = "Browse a config file to see its preview.";
                lblStatus.Text = "Ready. Please browse a config file to begin.";
                lblStatus.ForeColor = Color.Black;
                cmbEnvironment.SelectedIndex = -1;
            }
        }

        private void btnBrowseConfigFileToReplace_Click(object? sender, EventArgs e)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "Common Configs (*.config;*.xml;*.json;*.txt;*.toml)|*.config;*.xml;*.json;*.txt;*.toml|All Files (*.*)|*.*";
                openFileDialog.Title = "Select Configuration File to Replace";
                openFileDialog.CheckFileExists = false;

                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    txtConfigFileToReplacePath.Text = openFileDialog.FileName;
                }
            }
        }

        private void btnClearConfigFileToReplace_Click(object? sender, EventArgs e)
        {
            txtConfigFileToReplacePath.Text = string.Empty;
        }

        private void btnRefreshConfigs_Click(object? sender, EventArgs e)
        {
            lblStatus.Text = "Refreshing config files...";
            lblStatus.ForeColor = Color.DarkGray;

            InitializeEnvironmentSourceFiles();
            UpdateUIStateAndPreview();

            if (cmbEnvironment.Items.Count > 0)
            {
                lblStatus.Text = "Config files refreshed. Select an environment.";
                lblStatus.ForeColor = Color.Blue;
            }
            else
            {
                lblStatus.Text = "Config files refreshed. No standard environment files found.";
                lblStatus.ForeColor = Color.OrangeRed;
            }
        }

        private void cmbEnvironment_SelectedIndexChanged(object? sender, EventArgs e)
        {
            string? selectedEnvironmentDisplayName = cmbEnvironment.SelectedItem?.ToString();
            if (selectedEnvironmentDisplayName != null && environmentSourceFiles.ContainsKey(selectedEnvironmentDisplayName))
            {
                lblStatus.Text = $"Environment config '{selectedEnvironmentDisplayName}' selected for application.";
                lblStatus.ForeColor = Color.DarkGreen;
            }
            else
            {
                lblStatus.Text = "No environment selected.";
                lblStatus.ForeColor = Color.Black;
            }
            UpdateUIStateAndPreview();
        }

        private void btnApplyConfig_Click(object? sender, EventArgs e)
        {
            string targetPath = txtConfigFileToReplacePath.Text;
            string? selectedEnvironmentDisplayName = cmbEnvironment.SelectedItem?.ToString();

            if (string.IsNullOrWhiteSpace(targetPath) || string.IsNullOrWhiteSpace(selectedEnvironmentDisplayName))
            {
                lblStatus.Text = "Error: Please ensure a file is browsed and an environment is selected.";
                lblStatus.ForeColor = Color.Red;
                return;
            }

            if (!environmentSourceFiles.TryGetValue(selectedEnvironmentDisplayName, out string? relativeSourcePath) || string.IsNullOrWhiteSpace(relativeSourcePath))
            {
                lblStatus.Text = "Error: Could not determine source file for selected environment.";
                lblStatus.ForeColor = Color.Red;
                return;
            }

            string fullSourcePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativeSourcePath);

            if (!File.Exists(fullSourcePath))
            {
                lblStatus.Text = $"Error: Internal source file not found: '{fullSourcePath}'";
                lblStatus.ForeColor = Color.Red;
                return;
            }

            try
            {
                string? targetDirectory = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(targetDirectory) && !Directory.Exists(targetDirectory))
                {
                    Directory.CreateDirectory(targetDirectory);
                }

                File.Copy(fullSourcePath, targetPath, overwrite: true);

                string message = $"Configuration from '{selectedEnvironmentDisplayName}' applied successfully.\n" +
                                 $"Copied '{Path.GetFileName(fullSourcePath)}' to '{Path.GetFileName(targetPath)}'.";
                lblStatus.Text = "Success! " + message;
                lblStatus.ForeColor = Color.Green;
                MessageBox.Show(message, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                UpdateUIStateAndPreview();
            }
            catch (UnauthorizedAccessException)
            {
                lblStatus.Text = "Error: Permission denied. Cannot write to target file. Try running as administrator.";
                lblStatus.ForeColor = Color.Red;
                MessageBox.Show("Permission denied. Cannot write to the target configuration file. Please try running this application as an administrator.", "Permission Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (IOException ex) when ((ex.HResult & 0x0000FFFF) == 32)
            {
                lblStatus.Text = "Error: Target file is in use. Close the target application.";
                lblStatus.ForeColor = Color.Red;
                MessageBox.Show($"The target file '{targetPath}' is currently in use by another process. Please close the application that is using this file and try again.", "File In Use", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                lblStatus.Text = $"An unexpected error occurred: {ex.Message}";
                lblStatus.ForeColor = Color.Red;
                MessageBox.Show($"An unexpected error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void InitializeComponent()
        {
            this.SuspendLayout();
            this.ClientSize = new System.Drawing.Size(284, 261);
            this.Name = "Form1";
            this.ResumeLayout(false);
        }
    }
}