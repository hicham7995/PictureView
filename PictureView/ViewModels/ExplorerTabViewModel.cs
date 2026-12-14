namespace PictureView.ViewModels
{
    using System;
    using System.Collections.ObjectModel;
    using System.IO;
    using System.Linq;
    using System.Windows.Input;

    /// <summary>
    /// This class is created when using browse mode it's tab view model for browser tab -> only one is possible
    /// </summary>
    public class ExplorerTabViewModel : BindableBase
    {
        private string currentFolder;

        public ExplorerTabViewModel(ICommand openImageCommand)
        {
            this.OpenImageCommand = openImageCommand;
            this.GoToFolderCommand = new RelayCommand(_ => this.NavigateToCurrentPath());

            this.currentFolder = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures);
            this.BuildExplorerTree();
            this.LoadFiles(this.currentFolder);
        }

        /// <summary>
        /// The pane on the left
        /// </summary>
        public ObservableCollection<ExplorerItemViewModel> ExplorerTree { get; } = new ();

        /// <summary>
        /// The main pain
        /// </summary>
        public ObservableCollection<ExplorerFileViewModel> ExplorerFiles { get; } = new ();

        public ICommand OpenImageCommand { get; }

        public RelayCommand GoToFolderCommand { get; }

        public string CurrentFolder
        {
            get => this.currentFolder;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    return;
                }

                var fullPath = Path.GetFullPath(value);
                if (Directory.Exists(fullPath))
                {
                    this.LoadFiles(fullPath);
                }
            }
        }

        public void LoadFiles(string folder)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                {
                    return;
                }

                var fullPath = Path.GetFullPath(folder);
                this.SetProperty(ref this.currentFolder, fullPath);
                this.ExplorerFiles.Clear();

                foreach (var file in Directory.EnumerateFiles(fullPath).OrderBy(path => Path.GetFileName(path), StringComparer.OrdinalIgnoreCase))
                {
                    this.ExplorerFiles.Add(new ExplorerFileViewModel(file, this.OpenImageCommand));
                }
            }
            catch (Exception ex)
            {
                // Handle exceptions (e.g., log the error, show a message to the user, etc.)
                Console.WriteLine($"Error loading files from folder '{folder}': {ex.Message}");
            }
        }

        private void NavigateToCurrentPath()
        {
            var fullPath = Path.GetFullPath(this.currentFolder);
            if (Directory.Exists(fullPath))
            {
                this.LoadFiles(fullPath);
            }
        }      

        private void BuildExplorerTree()
        {
            this.ExplorerTree.Clear();

            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
            {
                this.ExplorerTree.Add(new ExplorerItemViewModel(drive.RootDirectory.FullName, this));
            }     
         }
    }
}
