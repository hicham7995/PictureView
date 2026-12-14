# PictureView: WPF Image Editor Tutorial

## 1. Purpose of this tutorial

This tutorial explains the implementation work that was completed for the PictureView application. It covers the project architecture, the main features added by the plan, the important code patterns, the test strategy, and the limitations found during a final review.

The application is a Windows desktop image viewer built with WPF. It uses Prism for dependency injection and application composition, the MVVM pattern for application state and commands, and NUnit for unit tests.

> Feature 17 from the original plan was not defined, so this tutorial documents features 1 through 16 and features 18 through 20.

## 2. Technology summary

### .NET and WPF

- **.NET 10** is the runtime and framework target.
- **WPF** provides the main window, menus, tab control, image display, and controls.
- **XAML** declares the UI structure and binds controls to view-model properties.

The application project is:

```text
PictureView/
```

The test project is:

```text
PictureViewerTests/
```

### Prism

Prism is used to:

- manage application startup
- create the shell window
- register services and view models
- provide dependency-injection containers

Relevant registration code is in `PictureView/App.xaml.cs`:

```csharp
protected override void RegisterTypes(IContainerRegistry containerRegistry)
{
	containerRegistry.RegisterScoped<IFileDialogService, FileDialogService>();
	containerRegistry.RegisterScoped<IMainWindowViewModel, MainWindowViewModel>();
	containerRegistry.RegisterScoped<IMainWindow, MainWindow>();
	containerRegistry.RegisterScoped<IApplicationShutDownService, ApplicationShutDownService>();
	containerRegistry.RegisterScoped<ExplorerTabViewModel>();
	containerRegistry.RegisterScoped<ImageTabViewModel>();
}

protected override Window CreateShell()
{
	return this.Container.Resolve<MainWindow>();
}
```

### MVVM

The main responsibilities are separated as follows:

- `MainWindow.xaml`: menu and tab UI
- `MainWindow.xaml.cs`: window events and UI-only behavior
- `MainWindowViewModel`: application commands and tab coordination
- `ImageTabViewModel`: image loading, saving, selection, clipboard operations, rename data, and display mode
- `IFileDialogService` and `FileDialogService`: open/save/print dialog abstraction

### NUnit and Moq

The tests use:

- NUnit as the test framework
- Moq for dialog and shutdown service mocks
- `[STAThread]` for tests that create or manipulate WPF objects

## 3. High-level application flow

```text
User action
	|
	v
XAML MenuItem or button
	|
	v
RelayCommand
	|
	v
MainWindowViewModel or ImageTabViewModel
	|
	v
Image, file, clipboard, dialog, or tab collection state changes
	|
	v
WPF data bindings refresh the UI
```

For example, a **Save As** action follows this path:

```text
Save As menu item
  -> SaveAsCommand
  -> SaveSelectedTabAs()
  -> IFileDialogService.SaveFile()
  -> ImageTabViewModel.SaveAs()
  -> RefreshSavedTab()
  -> replace tab with a refreshed ImageTabViewModel
  -> update selected tab and recent files
```

## 4. Tab management

### Tab close behavior

The `Tabs` collection stores every open tab:

```csharp
public ObservableCollection<object> Tabs { get; } = new();

private void CloseTab(object tab)
{
	int index = this.Tabs.IndexOf(tab);

	if (index < 0)
	{
		return;
	}

	this.Tabs.Remove(tab);

	if (this.SelectedTab == tab)
	{
		this.SelectedTab = this.Tabs.Count > 0
			? this.Tabs[Math.Min(index, this.Tabs.Count - 1)]
			: null;
	}
}
```

`CloseAllTabs()` clears the complete collection:

```csharp
private void CloseAllTabs()
{
	this.Tabs.Clear();
	this.SelectedTab = null;
}
```

The tab header binds to `CloseCommand`:

```xml
<DataTemplate>
	<DockPanel>
		<Button DockPanel.Dock="Right"
				Content="×"
				Width="20"
				Height="20"
				Padding="0"
				Command="{Binding DataContext.CloseCommand, RelativeSource={RelativeSource AncestorType=TabControl}}"
				CommandParameter="{Binding}"
				ToolTip="Close tab"/>

		<TextBlock Text="{Binding Title}"
				   VerticalAlignment="Center"
				   Margin="0,0,4,0"/>
	</DockPanel>
</DataTemplate>
```

The close command accepts a tab parameter. If no parameter is supplied, it closes the currently selected tab:

```csharp
this.CloseCommand = new RelayCommand(parameter =>
{
	if (parameter is null)
	{
		this.CloseSelectedTab();
	}
	else
	{
		this.CloseTab(parameter);
	}
});
```

## 5. Recent files

Every successfully opened file is added to `RecentFiles`:

```csharp
private void AddRecentFile(string filePath)
{
	this.RecentFiles.Remove(filePath);
	this.RecentFiles.Insert(0, filePath);

	while (this.RecentFiles.Count > 5)
	{
		this.RecentFiles.RemoveAt(this.RecentFiles.Count - 1);
	}
}
```

The collection is bound to the menu:

```xml
<MenuItem Header="Recent File" ItemsSource="{Binding RecentFiles}">
	<MenuItem.ItemContainerStyle>
		<Style TargetType="MenuItem">
			<Setter Property="Header" Value="{Binding}"/>
			<Setter Property="Command"
					Value="{Binding DataContext.RecentFileCommand,
								   RelativeSource={RelativeSource AncestorType=Window}}"/>
			<Setter Property="CommandParameter" Value="{Binding}"/>
		</Style>
	</MenuItem.ItemContainerStyle>
</MenuItem>
```

This keeps the five most recently opened paths and moves an already-listed path to the top instead of duplicating it.

## 6. Open and browse filters

The file-open dialog filter is:

```text
Handled images|*.png;*.tif;*.tiff;*.webp;*.avif;*.bmp;*.jpg;*.jpeg;*.ico
```

The browse/open file flow creates an `ImageTabViewModel` for every valid image path:

```csharp
private void OpenFiles(string[] files)
{
	foreach (string file in files.Where(File.Exists))
	{
		try
		{
			string fullPath = Path.GetFullPath(file);

			var tab = new ImageTabViewModel(
				fullPath,
				imageTab => this.CloseTab(imageTab));

			this.Tabs.Add(tab);
			this.SelectedTab = tab;
			this.AddRecentFile(fullPath);
		}
		catch
		{
			// Ignore files that cannot be loaded as images.
		}
	}
}
```

The broad `catch` prevents one invalid file from stopping the whole open operation. It can be improved later with logging or per-file user feedback.

## 7. Save and Save As

### Dialog abstraction

File operations are abstracted behind `IFileDialogService`:

```csharp
public interface IFileDialogService
{
	string[] OpenFiles(string filter, bool multiSelect);

	string SaveFile(string filter, string initialDirectory);

	bool PrintImage(BitmapSource image);
}
```

This abstraction makes save and print behavior easier to test.

### Save

The normal Save command saves the currently selected image to its existing path:

```csharp
private void SaveSelectedTab()
{
	if (this.SelectedTab is not ImageTabViewModel imageTab)
	{
		return;
	}

	imageTab.Save();
	this.RefreshSavedTab(imageTab);
}
```

### Save As

Save As begins in the Documents folder and remembers the last used save directory:

```csharp
string initialDirectory = this.lastSaveDirectory;

if (string.IsNullOrWhiteSpace(initialDirectory))
{
	initialDirectory = Environment.GetFolderPath(
		Environment.SpecialFolder.MyDocuments);
}

string filePath = this.fileDialogService.SaveFile(
	"PNG|*.png|JPG-JPEG|*.jpg|JPEG|*.jpeg|TIF-TIFF Rev 6|*.tif;*.tiff|" +
	"BMP-Windows Bitmap RGB 565|*.bmp|ICO-Windows Icon|*.ico|" +
	"GIF|*.gif|WebP|*.webp|AVIF|*.avif",
	initialDirectory);
```

After saving, the selected tab is replaced with a newly loaded tab:

```csharp
private void RefreshSavedTab(ImageTabViewModel savedTab)
{
	if (!File.Exists(savedTab.FilePath))
	{
		return;
	}

	int index = this.Tabs.IndexOf(savedTab);

	if (index < 0)
	{
		return;
	}

	var refreshed = new ImageTabViewModel(
		savedTab.FilePath,
		imageTab => this.CloseTab(imageTab));

	this.Tabs[index] = refreshed;
	this.SelectedTab = refreshed;
	this.AddRecentFile(refreshed.FilePath);
}
```

This ensures the tab title and path correspond to the newly saved or renamed file.

### Encoding

`ImageTabViewModel.SaveAs()` selects a WPF encoder from the destination extension:

```csharp
BitmapEncoder encoder = Path.GetExtension(filePath).ToLowerInvariant() switch
{
	".jpg" or ".jpeg" or ".jpe" or ".jfif" =>
		new JpegBitmapEncoder { QualityLevel = 95 },

	".png" => new PngBitmapEncoder(),
	".tif" or ".tiff" => new TiffBitmapEncoder(),
	".bmp" => new BmpBitmapEncoder(),
	".ico" => new PngBitmapEncoder(),
	_ => throw new NotSupportedException("The selected image format is not supported.")
};

encoder.Frames.Add(BitmapFrame.Create(this.Image));

using var stream = File.Create(filePath);
encoder.Save(stream);
```

## 8. Print behavior

The print service opens the WPF `PrintDialog`, creates an image visual, and sends that visual to the printer:

```csharp
public bool PrintImage(BitmapSource image)
{
	var dialog = new System.Windows.Controls.PrintDialog();

	if (dialog.ShowDialog() != true)
	{
		return false;
	}

	var visual = new System.Windows.Controls.Image
	{
		Source = image,
		Stretch = System.Windows.Media.Stretch.Uniform
	};

	dialog.PrintVisual(visual, "PictureView image print");
	return true;
}
```

The view model exposes the print command and executes it for the selected image tab:

```csharp
private void PrintSelectedTab()
{
	if (this.SelectedTab is ImageTabViewModel imageTab)
	{
		this.fileDialogService.PrintImage(imageTab.Image);
	}
}
```

## 9. Image selection

An image rectangle is tracked in the `ImageTabViewModel`:

```csharp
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

public bool HasSelection => this.selection.HasArea;
```

The XAML displays a selection rectangle over the image:

```xml
<Rectangle Stroke="White"
		   StrokeThickness="2"
		   Fill="#334D90FE"
		   HorizontalAlignment="Left"
		   VerticalAlignment="Top"
		   Margin="{Binding SelectionMargin}"
		   Width="{Binding SelectionWidth}"
		   Height="{Binding SelectionHeight}"
		   Visibility="{Binding SelectionVisibility}"/>
```

Mouse-down, mouse-move, and mouse-up events calculate the rectangle:

```csharp
private void Image_MouseMove(object sender, MouseEventArgs e)
{
	if (!this.selecting || sender is not Image image
		|| image.DataContext is not ImageTabViewModel tab)
	{
		return;
	}

	var end = e.GetPosition(image);

	tab.SetSelection(new Int32Rect(
		(int)Math.Max(0, Math.Min(this.selectionStart.X, end.X)),
		(int)Math.Max(0, Math.Min(this.selectionStart.Y, end.Y)),
		(int)Math.Abs(end.X - this.selectionStart.X),
		(int)Math.Abs(end.Y - this.selectionStart.Y)));
}
```

`SelectAll()` sets the rectangle to the complete pixel dimensions:

```csharp
public void SelectAll()
{
	this.Selection = new Int32Rect(
		0,
		0,
		this.Image.PixelWidth,
		this.Image.PixelHeight);
}
```

## 10. Copy, cut, paste, and delete

### Copy

Copy creates a cropped bitmap and places it on the Windows clipboard:

```csharp
public bool CopySelection()
{
	if (!this.HasSelection)
	{
		return false;
	}

	var copied = new CroppedBitmap(this.Image, this.Selection);
	Clipboard.SetImage(copied);
	return true;
}
```

### Cut

Cut copies the selection and then fills the rectangle with transparent pixels:

```csharp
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
```

### Delete

Delete fills the selection with opaque white:

```csharp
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
```

### Paste

Paste reads an image from the clipboard and writes it into the image at the selection origin or at `(0,0)`:

```csharp
public bool Paste()
{
	if (!Clipboard.ContainsImage())
	{
		return false;
	}

	BitmapSource pasted = Clipboard.GetImage();

	int x = this.HasSelection ? this.Selection.X : 0;
	int y = this.HasSelection ? this.Selection.Y : 0;

	this.PasteBitmap(pasted, x, y);
	this.IsModified = true;
	return true;
}
```

The view-model commands enable edit actions according to selection state:

```csharp
this.CopyCommand = new RelayCommand(
	_ => this.SelectedImage?.CopySelection(),
	_ => this.SelectedImage?.HasSelection == true);

this.CutCommand = new RelayCommand(
	_ => this.SelectedImage?.CutSelection(),
	_ => this.SelectedImage?.HasSelection == true);

this.PasteCommand = new RelayCommand(
	_ => this.SelectedImage?.Paste(),
	_ => this.SelectedImage is not null);

this.DeleteCommand = new RelayCommand(
	_ => this.SelectedImage?.DeleteSelection(),
	_ => this.SelectedImage?.HasSelection == true);
```

`CommandManager.InvalidateRequerySuggested()` is used after mouse selection to update command availability:

```csharp
private void Image_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
{
	if (sender is Image image)
	{
		this.selecting = false;
		image.ReleaseMouseCapture();
		CommandManager.InvalidateRequerySuggested();
	}
}
```

## 11. Rename

The Rename menu command raises a view-model event:

```csharp
this.RenameCommand = new RelayCommand(
	_ => this.RenameRequested?.Invoke(this, EventArgs.Empty),
	_ => this.SelectedTab is ImageTabViewModel);
```

The window handles the UI-specific dialog:

```csharp
var dialog = new Window
{
	Title = "Rename",
	Width = 360,
	Height = 150,
	WindowStartupLocation = WindowStartupLocation.CenterOwner,
	Owner = this
};

var textBox = new TextBox
{
	Text = imageTab.Title,
	Margin = new Thickness(12)
};

if (dialog.ShowDialog() == true)
{
	viewModel.RenameSelectedTab(textBox.Text);
}
```

The view model calls the image tab rename operation. The tab then updates its title and file path:

```csharp
File.Move(this.FilePath, destination);
this.FilePath = destination;
this.Title = Path.GetFileName(destination);
this.RaisePropertyChanged(nameof(this.FilePath));
this.RaisePropertyChanged(nameof(this.Title));
```

## 12. Full-screen, real size, and adjust-to-window

### Full screen

The view model exposes a boolean event to notify the window:

```csharp
public event EventHandler<bool>? FullScreenChanged;

private void ToggleFullScreen()
{
	this.isFullScreen = !this.isFullScreen;
	this.FullScreenChanged?.Invoke(this, this.isFullScreen);
}
```

The window hides the border and maximizes itself:

```csharp
viewModel.FullScreenChanged += (_, fullScreen) =>
{
	this.WindowStyle = fullScreen
		? WindowStyle.None
		: WindowStyle.SingleBorderWindow;

	this.WindowState = fullScreen
		? WindowState.Maximized
		: WindowState.Normal;
};
```

Escape restores the normal window:

```csharp
if (e.Key == Key.Escape && this.WindowState == WindowState.Maximized)
{
	this.WindowStyle = WindowStyle.SingleBorderWindow;
	this.WindowState = WindowState.Normal;
}
```

### Real size

Real size uses `Stretch.None` and the source pixel dimensions:

```csharp
public void UseRealSize()
{
	this.Stretch = Stretch.None;
	this.DisplayWidth = this.Image.PixelWidth;
	this.DisplayHeight = this.Image.PixelHeight;
}
```

### Adjust to window

Adjust-to-window removes explicit dimensions and uses uniform scaling:

```csharp
public void AdjustToWindow()
{
	this.Stretch = Stretch.Uniform;
	this.DisplayWidth = double.NaN;
	this.DisplayHeight = double.NaN;
}
```

In XAML:

```xml
<Image Source="{Binding Image}"
	   Stretch="{Binding Stretch}"
	   Width="{Binding DisplayWidth}"
	   Height="{Binding DisplayHeight}"/>
```

## 13. Menu wiring

The menu items are bound directly to view-model commands:

```xml
<MenuItem Header="Close" Command="{Binding CloseCommand}"/>
<MenuItem Header="Close all" Command="{Binding CloseAllCommand}"/>
<MenuItem Header="Save" Command="{Binding SaveCommand}"/>
<MenuItem Header="Save As" Command="{Binding SaveAsCommand}"/>
<MenuItem Header="Print" Command="{Binding PrintCommand}"/>

<MenuItem Header="Select All" Command="{Binding SelectAllCommand}"/>
<MenuItem Header="Cut" Command="{Binding CutCommand}"/>
<MenuItem Header="Copy" Command="{Binding CopyCommand}"/>
<MenuItem Header="Paste" Command="{Binding PasteCommand}"/>
<MenuItem Header="Delete" Command="{Binding DeleteCommand}"/>
<MenuItem Header="Rename" Command="{Binding RenameCommand}"/>
```

This keeps window code focused on UI events and removes most direct business logic from the menu handlers.

## 14. Testing strategy

### Build and test commands

Build the application:

```powershell
dotnet build .\PictureView\PictureView.csproj --no-restore
```

Build and run tests:

```powershell
dotnet test .\PictureViewerTests\PictureViewerTests.csproj --no-restore
```

### Relevant test example

The Save As test validates that the dialog result becomes the current tab file:

```csharp
[Test]
[STAThread]
public void Should_Open_Saved_As_File_In_Current_Tab()
{
	var dialogServiceMock = new Mock<IFileDialogService>();
	var shutdownMock = new Mock<IApplicationShutDownService>();

	var imagePath = Path.GetFullPath(
		"./ChatGPT Image 9 juil. 2025, 19_34_01.png");

	var destination = Path.Combine(
		Path.GetTempPath(),
		"PictureView-saved-as.png");

	dialogServiceMock
		.Setup(service => service.SaveFile(
			It.IsAny<string>(),
			It.IsAny<string>()))
		.Returns(destination);

	var viewmodel = new MainWindowViewModel(
		dialogServiceMock.Object,
		shutdownMock.Object);

	viewmodel.OpenCommand.Execute(imagePath);
	viewmodel.SaveAsCommand.Execute(null);

	var savedTab = viewmodel.SelectedTab as ImageTabViewModel;

	Assert.That(savedTab, Is.Not.Null);
	Assert.That(savedTab!.FilePath, Is.EqualTo(destination));
	Assert.That(savedTab.Title, Is.EqualTo("PictureView-saved-as.png"));
}
```

### Test areas added

The test suite now includes coverage for:

- close selected tab
- close all tabs
- recent-file count and reuse
- Save As
- print command delegation
- opening a saved As file in the current tab
- Select All enabling edit commands
- delete and modified state
- rename
- real-size mode
- adjust-to-window mode

The final targeted test run passed 48 of 48 tests.

## 15. Detailed implementation review

### Strengths

1. **Clear command structure**

   Main menu actions are represented by `RelayCommand` properties, making them reusable and testable.

2. **Useful service abstraction**

   `IFileDialogService` separates WPF dialogs from view-model behavior.

3. **State is centralized**

   The selected tab and open tabs live in `MainWindowViewModel`, while image-specific state lives in `ImageTabViewModel`.

4. **Recent-file behavior is bounded**

   The collection cannot grow beyond five entries.

5. **Selection operations are implemented in the image model**

   Copy, cut, paste, delete, and selection state are accessible without a UI dependency.

### Areas requiring attention

1. **Mouse selection coordinates need to account for image scaling**

   The selection rectangle currently uses coordinates from the rendered `Image` element and compares them directly with source pixel dimensions. These coordinates can differ if `Stretch` is `Uniform` or if the image is centered.

2. **Save format support is incomplete**

   The Save As filter includes WebP and AVIF, but `SaveAs()` currently has no native WebP or AVIF encoder in the switch. WebP and AVIF therefore need explicit codec support.

3. **Cut currently uses transparent pixels**

   The plan says to leave a blank; delete uses white. Cut may need a clearly specified blank color or transparency behavior.

4. **Clipboard paste is not placed to a new selection**

   Paste currently writes at the origin or selection origin but does not create a resulting selection rectangle for the pasted pixels.

5. **Rename validation is limited**

   The rename method checks whether the destination exists and whether a name was blank, but it does not return success/failure or surface a collision message to the user.

## 16. Feature coverage summary

| Feature | Status | Implementation |
|---|---|---|
| 1. Tab close icons | Implemented | `CloseCommand` and tab header button |
| 2. Recent files | Implemented | `RecentFiles` and `RecentFileCommand` |
| 3. Close selected tab | Implemented | `CloseCommand` / `CloseSelectedTab` |
| 4. Close all | Implemented | `CloseAllCommand` |
| 5. Save | Implemented | `SaveCommand` / `Save()` |
| 6. Save As | Implemented | Dialog service and encoder selection |
| 7. Print | Implemented | `PrintDialog.PrintVisual` |
| 8. Browse filter | Implemented | Filter for supported image extensions |
| 9. Refresh saved tab | Implemented | `RefreshSavedTab()` |
| 10. Cut disabled with no selection | Implemented | RelayCommand `CanExecute` predicate |
| 11. Select All and edit enabling | Implemented | `SelectAllCommand`, selection overlay |
| 12. Copy, cut, delete | Implemented | Clipboard and pixel operations |
| 13. Paste | Implemented | Clipboard image paste |
| 14. Delete selection | Implemented | White pixel fill |
| 15. Rename | Implemented | Rename dialog and `File.Move` |
| 16. Full screen | Implemented | Window state events and Escape handling |
| 17. Not provided | Not present in plan | No requirements were available |
| 18. Real size | Implemented | `Stretch.None` |
| 19. No adjustment | Implemented | Bound to real-size command |
| 20. Adjust to window | Implemented | `Stretch.Uniform` |

## 17. 5 suggestions for improvement

1. **Separate pixel selection from display coordinates**

   Convert mouse positions through an image-coordinate transformation so selection remains correct when the image is uniformly scaled or letterboxed. Use the same conversion for the selection rectangle and clipboard operations.

2. **Complete the save format encoder strategy**

   Support WebP and AVIF with an appropriate codec library or remove unsupported formats from the Save As filter. Also handle `.gif` consistently instead of offering it in the dialog while omitting it from the encoder switch.

3. **Add undo/redo and an unsaved-change warning**

   Track modification history for cut, delete, and paste operations. Add an undo stack and prompt before closing a modified tab or overwriting a file.

4. **Replace broad exception handling with structured errors**

   Do not silently ignore all image-load failures. Use logging and show a specific status message or per-file error dialog so users understand whether a format, file path, or permission is causing the failure.

5. **Add more integration and UI automation tests**

   Keep the NUnit view-model tests, then add mouse-coordinate tests, Save As format tests, clipboard tests, and WPF UI automation tests for menu bindings, full-screen Escape handling, rename cancellation, and tab X behavior.
