namespace PictureView.ViewModels
{
    using System.Windows.Input;

    public interface IMainWindowViewModel
    {
        ICommand OpenCommand { get; }

        object? SelectedTab { get; set; }

        bool ExplorerVisible { get; set; }

        string ExplorerRootPath { get; set; }

        RelayCommand QuitCommand { get; set; }

        RelayCommand BrowseCommand { get; set; }

        RelayCommand CloseCommand { get; }

        RelayCommand CloseAllCommand { get; }

        RelayCommand SaveCommand { get; }

        RelayCommand SaveAsCommand { get; }

        RelayCommand PrintCommand { get; }

        RelayCommand SelectAllCommand { get; }

        RelayCommand CopyCommand { get; }

        RelayCommand CutCommand { get; }

        RelayCommand PasteCommand { get; }

        RelayCommand DeleteCommand { get; }

        RelayCommand RenameCommand { get; }

        RelayCommand FullScreenCommand { get; }

        RelayCommand RealSizeCommand { get; }

        RelayCommand AdjustToWindowCommand { get; }

        event EventHandler<bool>? FullScreenChanged;

        event EventHandler? RenameRequested;

        void RenameSelectedTab(string newName);
    }
}
