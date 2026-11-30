# SPDX-License-Identifier: Apache-2.0
# Draws the original Lite.Addins GTK icons from geometric shapes.
# Run on Windows with PowerShell 7 and System.Drawing.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing.Common

function Draw-Path($graphics, $pen, [float[]] $coordinates)
{
  [Drawing.PointF[]] $points = for ($i = 0; $i -lt $coordinates.Length; $i += 2) {
    [Drawing.PointF]::new($coordinates[$i], $coordinates[$i + 1])
  }
  $graphics.DrawLines($pen, $points)
}

function Draw-Badge($graphics, $pen, $fill, [string] $symbol, [float] $x, [float] $y, [float] $size)
{
  $graphics.FillEllipse($fill, $x, $y, $size, $size)
  $state = $graphics.Save()

  try
  {
    $graphics.TranslateTransform($x, $y)
    $graphics.ScaleTransform($size / 12, $size / 12)
    switch ($symbol)
    {
      'check' {
        Draw-Path $graphics $pen @(3.2, 6.2, 5.2, 8.2, 8.8, 4.1)
      }
      'up' {
        Draw-Path $graphics $pen @(3.4, 6.2, 6, 3.6, 8.6, 6.2)
        $graphics.DrawLine($pen, 6, 4, 6, 8.9)
      }
      'plus' {
        $graphics.DrawLine($pen, 3.3, 6, 8.7, 6)
        $graphics.DrawLine($pen, 6, 3.3, 6, 8.7)
      }
    }
  }
  finally
  {
    $graphics.Restore($state)
  }
}

$root = Split-Path -Parent $PSScriptRoot
$gui = Join-Path $root 'Lite.Addins.Gui/icons'
$gtk3 = Join-Path $root 'Lite.Addins.GuiGtk3/icons'
foreach ($file in Get-ChildItem -LiteralPath $gui -Filter '*.png' -File) {
  $name = $file.BaseName
  if ($name -notmatch '^(?<kind>[a-z-]+?)(?:[-_](?<size>\d+))?(?<theme>~dark)?(?<selection>~sel)?(?<scale>@2x)?$') {
    throw "Unexpected GTK icon name $name"
  }

  $kind = $Matches.kind
  $size = if ($Matches.size) { [int] $Matches.size } else { 48 }

  if ($Matches.scale) { $size *= 2 }

  $foreground = if ($Matches.selection) { '#F5F8FF' } elseif ($Matches.theme) { '#C4D9FA' } else { '#263A5B' }
  $accent = if ($Matches.selection -or $Matches.theme) { '#71B6FF' } else { '#1460B1' }
  $muted = if ($Matches.selection -or $Matches.theme) { '#A0AFCA' } else { '#66758C' }

  $bitmap = [Drawing.Bitmap]::new($size, $size, [Drawing.Imaging.PixelFormat]::Format32bppArgb)
  $graphics = [Drawing.Graphics]::FromImage($bitmap)
  $strokeColor = if ($kind -eq 'plugin-disabled') { $muted } else { $foreground }
  $stroke = [Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml($strokeColor), 1.9)
  $detail = [Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml($accent), 1.65)
  $white = [Drawing.Pen]::new([Drawing.Color]::White, 1.65)
  $green = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#15724D'))
  $blue = [Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#2166AC'))

  try
  {
    $graphics.Clear([Drawing.Color]::Transparent)
    $graphics.SmoothingMode = [Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $graphics.ScaleTransform($size / 24, $size / 24)
    foreach ($pen in $stroke, $detail, $white) {
      $pen.LineJoin = [Drawing.Drawing2D.LineJoin]::Round
      $pen.StartCap = [Drawing.Drawing2D.LineCap]::Round
      $pen.EndCap = [Drawing.Drawing2D.LineCap]::Round
    }

    switch -Wildcard ($kind)
    {
      'plugin*' {
        # A module with recessed connector pins and two status indicators.
        Draw-Path $graphics $stroke @(8, 4, 16, 4, 19, 7, 19, 17, 16, 20, 8, 20, 5, 17, 5, 7, 8, 4)

        foreach ($y in 9, 15) {
          $graphics.DrawLine($stroke, 2.4, $y, 5, $y)
          $graphics.DrawLine($stroke, 19, $y, 21.6, $y)
        }

        $graphics.DrawLine($detail, 8.7, 9, 14.5, 9)
        $graphics.DrawLine($detail, 8.7, 13, 11.7, 13)

        switch ($kind) {
          'plugin' {}
          'plugin-avail' { Draw-Badge $graphics $white $green 'plus' 12 12 11 }
          'plugin-update' { Draw-Badge $graphics $white $blue 'up' 12 12 11 }
          'plugin-disabled' { $graphics.DrawLine($detail, 4.2, 20.2, 20, 4.4) }
          default { throw "Unknown module icon $name" }
        }
      }

      'package-x-generic' {
        Draw-Path $graphics $stroke @(12, 3, 21, 7.4, 21, 16.6, 12, 21, 3, 16.6, 3, 7.4, 12, 3)
        Draw-Path $graphics $stroke @(3, 7.4, 12, 12, 21, 7.4)
        $graphics.DrawLine($stroke, 12, 12, 12, 21)
        $graphics.DrawLine($detail, 8.5, 5, 16.5, 9.7)
      }

      # GTK composites the overlay canvas at the origin of the add-in icon.
      'installed-overlay' { Draw-Badge $graphics $white $green 'check' 10 0 14 }
      'update-available-overlay' { Draw-Badge $graphics $white $blue 'up' 10 0 14 }
      'download' {
        $graphics.DrawLine($stroke, 12, 3, 12, 14)
        Draw-Path $graphics $stroke @(7.7, 10.5, 12, 15, 16.3, 10.5)
        Draw-Path $graphics $detail @(4, 15.5, 4, 20, 20, 20, 20, 15.5)
      }

      'update' {
        $graphics.DrawArc($stroke, 4, 4, 16, 16, 43, 305)
        Draw-Path $graphics $detail @(20.7, 6.2, 20.1, 12, 14.7, 11.2)
      }

      'web-search' {
        $graphics.DrawEllipse($stroke, 3.2, 3.2, 14.3, 14.3)
        $graphics.DrawEllipse($detail, 7.7, 3.2, 5.3, 14.3)
        $graphics.DrawLine($detail, 4, 10.35, 16.8, 10.35)
        $graphics.DrawLine($stroke, 15.8, 15.8, 21, 21)
      }
      default {
        throw "Unknown GTK icon $name"
      }
    }

    $bitmap.Save($file.FullName, [Drawing.Imaging.ImageFormat]::Png)
    Copy-Item -LiteralPath $file.FullName -Destination (Join-Path $gtk3 $file.Name)
  }
  finally
  {
    foreach ($resource in $green, $blue, $stroke, $detail, $white, $graphics, $bitmap) {
      $resource.Dispose()
    }
  }
}
