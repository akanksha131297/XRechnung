# PowerShell script to create a basic ICO file for the application
# This creates a functional ICO file from a simple bitmap

Add-Type -AssemblyName System.Drawing

# Create a 32x32 bitmap for the icon
$bitmap = New-Object System.Drawing.Bitmap(32, 32)
$graphics = [System.Drawing.Graphics]::FromImage($bitmap)

# Set high quality rendering
$graphics.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$graphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality

# Create brushes and pens
$blueBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(0, 120, 212))  # Microsoft Blue
$whiteBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$greenBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(34, 197, 94))  # Green
$whitePen = New-Object System.Drawing.Pen([System.Drawing.Color]::White, 2)
$greenPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(34, 197, 94), 2)

try {
    # Fill background with blue
    $graphics.FillRectangle($blueBrush, 0, 0, 32, 32)
    
    # Draw document shape (rectangle with folded corner)
    $docRect = New-Object System.Drawing.Rectangle(6, 4, 16, 20)
    $graphics.FillRectangle($whiteBrush, $docRect)
    
    # Draw folded corner
    $cornerPoints = @(
        [System.Drawing.Point]::new(18, 4),
        [System.Drawing.Point]::new(22, 8),
        [System.Drawing.Point]::new(18, 8)
    )
    $graphics.FillPolygon($blueBrush, $cornerPoints)
    
    # Draw document lines
    for ($i = 0; $i -lt 3; $i++) {
        $y = 12 + ($i * 3)
        $graphics.DrawLine($whitePen, 8, $y, 18, $y)
    }
    
    # Draw checkmark circle background
    $graphics.FillEllipse($greenBrush, 18, 18, 12, 12)
    
    # Draw checkmark
    $checkPoints = @(
        [System.Drawing.Point]::new(21, 24),
        [System.Drawing.Point]::new(23, 26),
        [System.Drawing.Point]::new(27, 22)
    )
    $graphics.DrawLines($whitePen, $checkPoints)
    
    # Save as ICO file
    $iconPath = Join-Path $PSScriptRoot "icon.ico"
    
    # Convert bitmap to icon format
    $icon = [System.Drawing.Icon]::FromHandle($bitmap.GetHicon())
    $fileStream = New-Object System.IO.FileStream($iconPath, [System.IO.FileMode]::Create)
    $icon.Save($fileStream)
    $fileStream.Close()
    
    Write-Host "✅ Icon created successfully: $iconPath" -ForegroundColor Green
    Write-Host "Icon size: 32x32 pixels" -ForegroundColor Gray
    Write-Host "Design: Blue document with green checkmark" -ForegroundColor Gray
    
} catch {
    Write-Host "❌ Error creating icon: $_" -ForegroundColor Red
    Write-Host "Fallback: Application will run without custom icon" -ForegroundColor Yellow
} finally {
    # Clean up resources
    $graphics.Dispose()
    $bitmap.Dispose()
    $blueBrush.Dispose()
    $whiteBrush.Dispose()
    $greenBrush.Dispose()
    $whitePen.Dispose()
    $greenPen.Dispose()
}
