namespace PictureView.ViewModels
{
    using System;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Windows;
    using System.Windows.Media;
    using System.Windows.Media.Imaging;

    public class ImageTabViewModel : BindableBase
    {
        private Int32Rect selection;
        private BitmapSource image;
        private Stretch stretch = Stretch.Uniform;
        private double displayWidth = double.NaN;
        private double displayHeight = double.NaN;

        public ImageTabViewModel(string filePath, Action<ImageTabViewModel>? close = null)
        {
            this.FilePath = Path.GetFullPath(filePath);
            this.Title = Path.GetFileName(this.FilePath);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.UriSource = new Uri("file:///" + this.FilePath.Replace("\\", "/"));
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.EndInit();
            bmp.Freeze();

            this.image = bmp;
            this.CloseCommand = new RelayCommand(_ => close?.Invoke(this));
        }

        public string Title { get; private set; }

        public string FilePath { get; private set; }

        public BitmapSource Image
        {
            get => this.image;
            private set => this.SetProperty(ref this.image, value);
        }

        public RelayCommand CloseCommand { get; }

        public bool HasSelection => this.selection.HasArea;

        public bool IsModified { get; private set; }

        public Int32Rect Selection
        {
            get => this.selection;
            private set
            {
                this.selection = value;
                this.RaisePropertyChanged(nameof(this.HasSelection));
                this.RaisePropertyChanged(nameof(this.SelectionVisibility));
                this.RaisePropertyChanged(nameof(this.SelectionMargin));
                this.RaisePropertyChanged(nameof(this.SelectionWidth));
                this.RaisePropertyChanged(nameof(this.SelectionHeight));
            }
        }

        public Visibility SelectionVisibility => this.HasSelection ? Visibility.Visible : Visibility.Collapsed;

        public Thickness SelectionMargin => new(this.Selection.X, this.Selection.Y, 0, 0);

        public double SelectionWidth => this.Selection.Width;

        public double SelectionHeight => this.Selection.Height;

        public Stretch Stretch
        {
            get => this.stretch;
            set => this.SetProperty(ref this.stretch, value);
        }

        public double DisplayWidth
        {
            get => this.displayWidth;
            set => this.SetProperty(ref this.displayWidth, value);
        }

        public double DisplayHeight
        {
            get => this.displayHeight;
            set => this.SetProperty(ref this.displayHeight, value);
        }

        public void SelectAll()
        {
            this.Selection = new Int32Rect(0, 0, this.Image.PixelWidth, this.Image.PixelHeight);
        }

        public void SetSelection(Int32Rect rect)
        {
            int x = Math.Clamp(rect.X, 0, this.Image.PixelWidth);
            int y = Math.Clamp(rect.Y, 0, this.Image.PixelHeight);
            int width = Math.Clamp(rect.Width, 0, this.Image.PixelWidth - x);
            int height = Math.Clamp(rect.Height, 0, this.Image.PixelHeight - y);
            this.Selection = new Int32Rect(x, y, width, height);
        }

        public bool CopySelection()
        {
            if (!this.HasSelection)
            {
                return false;
            }

            try
            {
                var copied = new CroppedBitmap(this.Image, this.Selection);
                Clipboard.SetImage(copied);
                return true;
            }
            catch (ExternalException)
            {
                return false;
            }
        }

        public bool CutSelection()
        {
            if (!this.CopySelection())
            {
                return false;
            }

            this.FillSelection(0, 0, 0, 0);
            this.IsModified = true;
            this.Selection = new Int32Rect();
            return true;
        }

        public bool Paste()
        {
            if (!Clipboard.ContainsImage())
            {
                return false;
            }

            try
            {
                BitmapSource pasted = Clipboard.GetImage();
                int x = this.HasSelection ? this.Selection.X : 0;
                int y = this.HasSelection ? this.Selection.Y : 0;
                this.PasteBitmap(pasted, x, y);
                this.IsModified = true;
                return true;
            }
            catch (ExternalException)
            {
                return false;
            }
        }

        public bool DeleteSelection()
        {
            if (!this.HasSelection)
            {
                return false;
            }

            this.FillSelection(255, 255, 255, 255);
            this.IsModified = true;
            this.Selection = new Int32Rect();
            return true;
        }

        public void UseRealSize()
        {
            this.Stretch = Stretch.None;
            this.DisplayWidth = this.Image.PixelWidth;
            this.DisplayHeight = this.Image.PixelHeight;
        }

        public void AdjustToWindow()
        {
            this.Stretch = Stretch.Uniform;
            this.DisplayWidth = double.NaN;
            this.DisplayHeight = double.NaN;
        }

        public void Rename(string newName)
        {
            if (string.IsNullOrWhiteSpace(newName))
            {
                return;
            }

            if (!newName.Contains('.') && Path.GetExtension(this.FilePath) is string extension && extension.Length > 0)
            {
                newName += extension;
            }

            string destination = Path.Combine(Path.GetDirectoryName(this.FilePath) ?? string.Empty, newName);
            if (string.Equals(this.FilePath, destination, StringComparison.OrdinalIgnoreCase) || File.Exists(destination))
            {
                return;
            }

            File.Move(this.FilePath, destination);
            this.FilePath = destination;
            this.Title = Path.GetFileName(destination);
            this.RaisePropertyChanged(nameof(this.FilePath));
            this.RaisePropertyChanged(nameof(this.Title));
        }

        public void Save()
        {
            this.SaveAs(this.FilePath);
        }

        public void SaveAs(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                return;
            }

            BitmapEncoder encoder = Path.GetExtension(filePath).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" or ".jpe" or ".jfif" => new JpegBitmapEncoder { QualityLevel = 95 },
                ".png" => new PngBitmapEncoder(),
                ".tif" or ".tiff" => new TiffBitmapEncoder(),
                ".bmp" => new BmpBitmapEncoder(),
                ".ico" => new PngBitmapEncoder(),
                _ => throw new NotSupportedException("The selected image format is not supported.")
            };

            encoder.Frames.Add(BitmapFrame.Create(this.Image));
            using var stream = File.Create(filePath);
            encoder.Save(stream);

            this.FilePath = Path.GetFullPath(filePath);
            this.Title = Path.GetFileName(filePath);
            this.IsModified = false;
            this.RaisePropertyChanged(nameof(this.FilePath));
            this.RaisePropertyChanged(nameof(this.Title));
        }

        private void FillSelection(byte red, byte green, byte blue, byte alpha)
        {
            var writable = new WriteableBitmap(this.Image);
            int stride = writable.PixelWidth * 4;
            var pixels = new byte[stride * writable.PixelHeight];
            writable.CopyPixels(pixels, stride, 0);

            for (int y = this.Selection.Y; y < this.Selection.Y + this.Selection.Height; y++)
            {
                for (int x = this.Selection.X; x < this.Selection.X + this.Selection.Width; x++)
                {
                    int offset = (y * stride) + (x * 4);
                    if (offset + 3 >= pixels.Length)
                    {
                        continue;
                    }

                    pixels[offset] = blue;
                    pixels[offset + 1] = green;
                    pixels[offset + 2] = red;
                    pixels[offset + 3] = alpha;
                }
            }

            writable.WritePixels(new Int32Rect(0, 0, writable.PixelWidth, writable.PixelHeight), pixels, stride, 0);
            writable.Freeze();
            this.Image = writable;
        }

        private void PasteBitmap(BitmapSource pasted, int x, int y)
        {
            var writable = new WriteableBitmap(this.Image);
            var formatted = new FormatConvertedBitmap(pasted, PixelFormats.Bgra32, null, 0);
            int width = Math.Min(formatted.PixelWidth, writable.PixelWidth - x);
            int height = Math.Min(formatted.PixelHeight, writable.PixelHeight - y);
            if (width <= 0 || height <= 0)
            {
                return;
            }

            int stride = width * 4;
            var pixels = new byte[stride * height];
            formatted.CopyPixels(new Int32Rect(0, 0, width, height), pixels, stride, 0);
            writable.WritePixels(new Int32Rect(x, y, width, height), pixels, stride, 0);
            writable.Freeze();
            this.Image = writable;
        }
    }
}
