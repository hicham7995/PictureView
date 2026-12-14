## Feature one
On each tab add a close icon on the top right
The icon should be a builtin close icon the 'x' icon
Add the behavior in the ImageTabViewModel
Add also relevant test for the Feature
## Feature two
  The MenuItem Recent File located in the MainWindow.xaml
  Each time a open a file i would like to add up to last 5 open files in this menu so I can open them direclty
  The behavior to be added in the MainWindowViewModel
  Add the tests as usual
## Feature three
  On the MainWindow when I click the close menu button it should close the selected tab
  The behavior to be added in the MainWindowViewModel
  Add the tests as usual
## Feature Four
  On the MainWindow when I click the "close all" button it should close all the opened tabs
  The behavior to be added in the MainWindowViewModel
  Add the tests as usual
## Feature Five
  On the MainWindow when I click the "Save" button it should save to disk the opened file.
  If There are multiple tabs, the "Save" button should save the selected tab
  Add the covering tests as usual
## Feature Six
  On the MainWindow when I click the "Save As" button it should display a "Save As" dialog box
  The dialog box should point to "Document" folder by default, or the last used folder if already used.
  On the type of file, it should suggest current list to use : PNG - Portable Network Graphic, TIF-TIFF Rev 6, WebP-Webp,AVIF-Avif,Bmp-Windows Bitmap RGB 565,JPG-JPEGLI,ICO-Windows Icon
  When a format is selected in the list, the file should use this format to be saved with, for example if I select JPG it will save the file to Jpg format
  Add the covering tests as usual
## Feature Seven
  On the MainWindow when I click the "Print" button it should display the "Print" dialog box with the preview of the image to be printed, the print to use
  And when I click ok it should print the image
  Add the covering tests as usual
 ## Feature eight
  The Tab of the Menu -> Browse should show only handled files : PNG, Tif, WebP, Avif,bmp,jpg and ico
  Add usual tests and coverage
 ## Feature nine
   After the save as was validated and save, the current tab should open the newly created file
   Samething for the save button if something was changed.
   Add usual tests and coverage
  ## Feature Ten 
  The Edtion "cut" menu should be disabled if nothing was selected on the screen
  ## Feature Eleven
 The Edition "Select all" should select all the picture.
 A white grid should be visible and round all the picture showing that all the picture was selected
 Then the coypy button and the cut button should be enabled
 Add usual tests coverage
 
## Feature Twelve
  If something was selected on the screen, when I click the copy button or the cut button
  Then I should put on the clipboard the selected part of the screen
  When I click the cut button then it should be removed from the screen, leaving a blank
  Add usual tests and coverage
## Feature Thirtheen
  If something is on the clipboard and I click on the past button
  Then it should be pasted on selected part of the screen
  Add usual tests and coverage
## Feature Fourteen
  If something was selected on the screen, when I click the delete button
  Then It should be removed from the screen and leave a blank instead
  Add usual tests and coverage
 ## Feature Fifthteen
  If I click the Edition->rename button then a small dialog box should appear with cancel or ok buttons
  Then I could put a name to rename the current selected tab
  When I click ok then the file is renamed with the new name and we keep the focus on the newly renamed file
  If I click cancel nothing happen
    Add usual tests and coverage
## Feature Sixteen
 If I click on View Full Screen
 The current tab/ picture should be displayed Full screen.
 I need to type Esc to go out of mode Full Screen
 Add Usual tests and coverage
## Feature Eighteen 
  If I click on View Real size
 The current tab/ picture should be displayed with the Real Size format.
 Add Usual tests and coverage
## Feature NineTeen
  if I click on View -> Adjust -> No Adjustement
  Then the current Tab/Picture Should be displated with the Real Size Format.
  Add Usual tests and coverage
## Feature Twenty
  if I click on View -> Adjust -> Adjust to the size of the window
  Then the current Tab/Picture Should be adjusted to the size of the window
  Add Usual tests and coverage
  