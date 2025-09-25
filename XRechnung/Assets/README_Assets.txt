XRechnung Validator - Assets Directory
=========================================

This directory should contain the following asset files:

REQUIRED FILES:
--------------
1. icon.ico - Application icon (referenced in MainWindow.xaml)
   - Size: 16x16, 32x32, 48x48, 256x256 pixels
   - Format: Windows ICO file
   - Purpose: Window title bar icon and taskbar icon

RECOMMENDED FILES:
------------------
2. app-icon-48.png - Application icon for about dialog
3. validation-success.png - Success indicator icon
4. validation-error.png - Error indicator icon  
5. validation-warning.png - Warning indicator icon
6. file-icon.png - File selection icon
7. splash-logo.png - Startup splash screen logo (if implemented)

ASSETS CREATION:
----------------
To create these assets:
1. Design icons using tools like:
   - Adobe Illustrator/Photoshop
   - GIMP (free)
   - Online icon generators
   - Visual Studio Image Library

2. For the main application icon (icon.ico):
   - Create a square design representing document validation
   - Suggested elements: document + checkmark + German flag colors
   - Export as ICO with multiple resolutions

3. Color scheme suggestions:
   - Primary: #0078d4 (Microsoft Blue)
   - Success: #107c10 (Green)
   - Warning: #ff8c00 (Orange)  
   - Error: #d13438 (Red)
   - German flag: #000000, #dd0000, #ffce00

PLACEHOLDER SOLUTION:
--------------------
Until proper icons are created, you can:
1. Remove the Icon="/Assets/icon.ico" line from MainWindow.xaml
2. Or download free icons from:
   - https://iconmonstr.com/
   - https://heroicons.com/
   - https://feathericons.com/

LEGAL NOTES:
------------
- Ensure all icons are properly licensed for commercial use
- Consider trademark/copyright when using official logos
- Document source and license of each asset file
