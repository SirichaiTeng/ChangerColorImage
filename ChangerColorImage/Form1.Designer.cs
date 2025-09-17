using System.Drawing.Imaging;

namespace ChangerColorImage
{
    public partial class Form1 : Form
    {
        private TextBox txtOldColor;
        private TextBox txtNewColor;
        private Button btnBrowseFolder;
        private Button btnProcess;
        private Label lblStatus;
        private Label lblOldColor;
        private Label lblNewColor;
        private Label lblSelectedFolder;
        private string selectedFolderPath = "";
        private void InitializeComponent()
        {
            this.SuspendLayout();

            // Form properties
            this.Text = "Gutter Line Color Changer for Ragnarok Map Tiles";
            this.Size = new Size(500, 300);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;

            // Old Color Label
            lblOldColor = new Label();
            lblOldColor.Text = "Old Color (Hex):";
            lblOldColor.Location = new Point(20, 20);
            lblOldColor.Size = new Size(100, 20);
            this.Controls.Add(lblOldColor);

            // Old Color TextBox
            txtOldColor = new TextBox();
            txtOldColor.Text = "#FFFFFF";
            txtOldColor.Location = new Point(130, 18);
            txtOldColor.Size = new Size(100, 22);
            this.Controls.Add(txtOldColor);

            // New Color Label
            lblNewColor = new Label();
            lblNewColor.Text = "New Color (Hex):";
            lblNewColor.Location = new Point(250, 20);
            lblNewColor.Size = new Size(100, 20);
            this.Controls.Add(lblNewColor);

            // New Color TextBox
            txtNewColor = new TextBox();
            txtNewColor.Text = "#B3FFFD";
            txtNewColor.Location = new Point(360, 18);
            txtNewColor.Size = new Size(100, 22);
            this.Controls.Add(txtNewColor);

            // Browse Folder Button
            btnBrowseFolder = new Button();
            btnBrowseFolder.Text = "Browse Folder";
            btnBrowseFolder.Location = new Point(20, 60);
            btnBrowseFolder.Size = new Size(120, 30);
            btnBrowseFolder.Click += BtnBrowseFolder_Click;
            this.Controls.Add(btnBrowseFolder);

            // Selected Folder Label
            lblSelectedFolder = new Label();
            lblSelectedFolder.Text = "No folder selected";
            lblSelectedFolder.Location = new Point(150, 65);
            lblSelectedFolder.Size = new Size(320, 20);
            lblSelectedFolder.ForeColor = Color.Gray;
            this.Controls.Add(lblSelectedFolder);

            // Process Button
            btnProcess = new Button();
            btnProcess.Text = "Process Images";
            btnProcess.Location = new Point(20, 110);
            btnProcess.Size = new Size(120, 30);
            btnProcess.Enabled = false;
            btnProcess.Click += BtnProcess_Click;
            this.Controls.Add(btnProcess);

            // Status Label
            lblStatus = new Label();
            lblStatus.Text = "Ready";
            lblStatus.Location = new Point(20, 160);
            lblStatus.Size = new Size(450, 60);
            lblStatus.ForeColor = Color.Blue;
            this.Controls.Add(lblStatus);

            this.ResumeLayout();
        }

        private void BtnBrowseFolder_Click(object sender, EventArgs e)
        {
            using (var folderDialog = new FolderBrowserDialog())
            {
                folderDialog.Description = "Select folder containing PNG/BMP images";
                folderDialog.ShowNewFolderButton = false;

                if (folderDialog.ShowDialog() == DialogResult.OK)
                {
                    selectedFolderPath = folderDialog.SelectedPath;
                    lblSelectedFolder.Text = Path.GetFileName(selectedFolderPath);
                    lblSelectedFolder.ForeColor = Color.Green;
                    btnProcess.Enabled = true;
                }
            }
        }

        private async void BtnProcess_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(selectedFolderPath))
            {
                MessageBox.Show("Please select a folder first!", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Validate color inputs
            Color oldColor, newColor;
            try
            {
                oldColor = ColorTranslator.FromHtml(txtOldColor.Text.Trim());
                newColor = ColorTranslator.FromHtml(txtNewColor.Text.Trim());
            }
            catch
            {
                MessageBox.Show("Invalid color format! Please use hex format like #FFFFFF", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnProcess.Enabled = false;
            btnBrowseFolder.Enabled = false;

            try
            {
                await ProcessImages(oldColor, newColor);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error processing images: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnProcess.Enabled = true;
                btnBrowseFolder.Enabled = true;
            }
        }

        private async Task ProcessImages(Color oldColor, Color newColor)
        {
            // Get all PNG and BMP files
            var imageFiles = Directory.GetFiles(selectedFolderPath, "*.*", SearchOption.TopDirectoryOnly)
                .Where(file => file.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ||
                              file.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase))
                .ToArray();

            if (imageFiles.Length == 0)
            {
                lblStatus.Text = "No PNG or BMP files found in selected folder!";
                lblStatus.ForeColor = Color.Red;
                return;
            }

            // Create output folder
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string outputFolder = Path.Combine(Path.GetDirectoryName(selectedFolderPath), $"Getter_{timestamp}");
            Directory.CreateDirectory(outputFolder);

            lblStatus.Text = $"Processing {imageFiles.Length} images...";
            lblStatus.ForeColor = Color.Blue;
            Application.DoEvents();

            int processedCount = 0;
            int modifiedCount = 0;

            await Task.Run(() =>
            {
                foreach (string imagePath in imageFiles)
                {
                    try
                    {
                        bool wasModified = ProcessSingleImage(imagePath, outputFolder, oldColor, newColor);
                        if (wasModified) modifiedCount++;
                        processedCount++;

                        // Update status on UI thread
                        this.Invoke(new Action(() =>
                        {
                            lblStatus.Text = $"Processing... {processedCount}/{imageFiles.Length} files";
                            Application.DoEvents();
                        }));
                    }
                    catch (Exception ex)
                    {
                        // Log error but continue processing other files
                        Console.WriteLine($"Error processing {Path.GetFileName(imagePath)}: {ex.Message}");
                    }
                }
            });

            lblStatus.Text = $"Done! Processed {processedCount} files, Modified {modifiedCount} files.\nOutput folder: {Path.GetFileName(outputFolder)}";
            lblStatus.ForeColor = Color.Green;

            // Open output folder
            System.Diagnostics.Process.Start("explorer.exe", outputFolder);
        }

        private bool ProcessSingleImage(string inputPath, string outputFolder, Color oldColor, Color newColor)
        {
            using (var bitmap = new Bitmap(inputPath))
            {
                bool hasChanges = false;
                int tolerance = 10; // Tolerance for color matching

                // Process each pixel safely
                for (int y = 0; y < bitmap.Height; y++)
                {
                    for (int x = 0; x < bitmap.Width; x++)
                    {
                        Color pixelColor = bitmap.GetPixel(x, y);

                        // Check if pixel color is close to old color
                        if (IsColorSimilar(pixelColor.R, pixelColor.G, pixelColor.B, oldColor, tolerance))
                        {
                            // Replace with new color, keep original alpha
                            Color newPixelColor = Color.FromArgb(pixelColor.A, newColor.R, newColor.G, newColor.B);
                            bitmap.SetPixel(x, y, newPixelColor);
                            hasChanges = true;
                        }
                    }
                }

                // Save to output folder
                string outputPath = Path.Combine(outputFolder, Path.GetFileName(inputPath));
                bitmap.Save(outputPath, GetImageFormat(inputPath));

                return hasChanges;
            }
        }

        private bool IsColorSimilar(byte r, byte g, byte b, Color targetColor, int tolerance)
        {
            return Math.Abs(r - targetColor.R) <= tolerance &&
                   Math.Abs(g - targetColor.G) <= tolerance &&
                   Math.Abs(b - targetColor.B) <= tolerance;
        }

        private ImageFormat GetImageFormat(string filePath)
        {
            string extension = Path.GetExtension(filePath).ToLower();
            switch (extension)
            {
                case ".png":
                    return ImageFormat.Png;
                case ".bmp":
                    return ImageFormat.Bmp;
                default:
                    return ImageFormat.Png;
            }
        }

    }
}
