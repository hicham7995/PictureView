namespace PictureView
{
    using PictureView.ViewModels;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Input;

    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window, IMainWindow
    {
        private Point selectionStart;

        private bool selecting;

        public MainWindow(IMainWindowViewModel viewModel)
        {
            this.InitializeComponent();
            this.DataContext = viewModel;
            viewModel.FullScreenChanged += (_, fullScreen) =>
            {
                this.WindowStyle = fullScreen ? WindowStyle.None : WindowStyle.SingleBorderWindow;
                this.WindowState = fullScreen ? WindowState.Maximized : WindowState.Normal;
            };
            viewModel.RenameRequested += (_, _) => this.ShowRenameDialog(viewModel);
        }

        private void MainWindow_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && this.WindowState == WindowState.Maximized)
            {
                this.WindowStyle = WindowStyle.SingleBorderWindow;
                this.WindowState = WindowState.Normal;
            }
        }

        private void ShowRenameDialog(IMainWindowViewModel viewModel)
        {
            if (viewModel.SelectedTab is not ImageTabViewModel imageTab)
            {
                return;
            }

            var dialog = new Window
            {
                Title = "Rename",
                Width = 360,
                Height = 150,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this
            };

            var textBox = new TextBox { Text = imageTab.Title, Margin = new Thickness(12) };
            var okButton = new Button { Content = "OK", Width = 80, Margin = new Thickness(6), IsDefault = true };
            var cancelButton = new Button { Content = "Cancel", Width = 80, Margin = new Thickness(6), IsCancel = true };

            okButton.Click += (_, _) => dialog.DialogResult = true;

            var buttons = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            buttons.Children.Add(okButton);
            buttons.Children.Add(cancelButton);

            var panel = new StackPanel();
            panel.Children.Add(textBox);
            panel.Children.Add(buttons);
            dialog.Content = panel;

            if (dialog.ShowDialog() == true)
            {
                viewModel.RenameSelectedTab(textBox.Text);
            }
        }

        private void Image_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is Image image && image.DataContext is ImageTabViewModel)
            {
                this.selecting = true;
                this.selectionStart = e.GetPosition(image);
                image.CaptureMouse();
            }
        }

        private void Image_MouseMove(object sender, MouseEventArgs e)
        {
            if (!this.selecting || sender is not Image image || image.DataContext is not ImageTabViewModel tab)
            {
                return;
            }

            var end = e.GetPosition(image);
            tab.SetSelection(new System.Windows.Int32Rect(
                (int)Math.Max(0, Math.Min(this.selectionStart.X, end.X)),
                (int)Math.Max(0, Math.Min(this.selectionStart.Y, end.Y)),
                (int)Math.Abs(end.X - this.selectionStart.X),
                (int)Math.Abs(end.Y - this.selectionStart.Y)));
        }

        private void Image_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is Image image)
            {
                this.selecting = false;
                image.ReleaseMouseCapture();
                CommandManager.InvalidateRequerySuggested();
            }
        }

        private void TreeViewItem_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (sender is not FrameworkElement element)
            {
                return;
            }

            var item = element.DataContext as ExplorerItemViewModel;
            item?.OnSelected();
        }

        private void FileItem_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListView listView)
            {
                var selected = listView.SelectedItem as ExplorerFileViewModel;
                selected?.OpenCommand.Execute(null);
                return;
            }

            if (sender is FrameworkElement element)
            {
                var file = element.DataContext as ExplorerFileViewModel;
                file?.OpenCommand.Execute(null);
            }
        }
    }
}
