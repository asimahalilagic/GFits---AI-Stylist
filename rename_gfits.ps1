$ErrorActionPreference = "Stop"

function Write-Step {
    param([string]$Message)
    Write-Host "`n[STEP] $Message" -ForegroundColor Cyan
}

function Write-Success {
    param([string]$Message)
    Write-Host "  [OK] $Message" -ForegroundColor Green
}

function Write-Info {
    param([string]$Message)
    Write-Host "  [INFO] $Message" -ForegroundColor Gray
}

# 1. Define paths
$root = Get-Location
$solutionFile = Join-Path $root "GFits.sln"

Write-Step "analyzing directory structure..."

# Map of OldProjectName -> NewProjectFolder found on disk
# We observed that folders are already named GFits.*, but SLN points to AiAgents.*
# We need to explicitly map the SLN entries to the existing GFits folders.

$projectMappings = @{
    "AiAgents.Core" = "GFits.Core"
    "AiAgents.StylistAgent" = "GFits.StylistAgent"
    "AiAgents.StylistAgent.Infrastructure" = "GFits.StylistAgent.Infrastructure"
    "AiAgents.StylistAgent.Web" = "GFits.StylistAgent.Web"
}

# 2. Update Solution File
Write-Step "Updating GFits.sln references..."
if (Test-Path $solutionFile) {
    $slnContent = Get-Content $solutionFile -Raw
    
    foreach ($key in $projectMappings.Keys) {
        $oldPath = "$key\$key.csproj"
        $newFolder = $projectMappings[$key]
        
        # Check if the new csproj exists in the new folder
        # It usually should be GFits.Component.csproj based on folder name
        # But let's verify what's actually there or assume standard naming GFits.*
        
        $newProjectName = $newFolder # e.g. GFits.Core
        $newCsprojName = "$newProjectName.csproj"
        $newPath = "$newFolder\$newCsprojName"
        
        # Replace in SLN
        # Pattern: "AiAgents.Core", "AiAgents.Core\AiAgents.Core.csproj"
        # Replacement: "GFits.Core", "GFits.Core\GFits.Core.csproj"
        
        if ($slnContent -match [regex]::Escape($oldPath)) {
            Write-Info "Fixing reference for $key -> $newProjectName"
            $slnContent = $slnContent -replace [regex]::Escape($oldPath), $newPath
            $slnContent = $slnContent -replace [regex]::Escape("""$key"""), """$newProjectName"""
        }
    }
    
    $slnContent | Set-Content $solutionFile
    Write-Success "Solution file updated."
} else {
    Write-Warning "GFits.sln not found!"
}

# 3. Rename .csproj files if they are still using old names inside GFits folders
Write-Step "Checking and renaming .csproj files..."
$gfitsFolders = Get-ChildItem -Directory -Filter "GFits.*"
foreach ($folder in $gfitsFolders) {
    # Look for AiAgents.*.csproj inside
    $oldProjs = Get-ChildItem -Path $folder.FullName -Filter "AiAgents.*.csproj"
    foreach ($proj in $oldProjs) {
        $newName = $proj.Name -replace "AiAgents", "GFits"
        $newPath = Join-Path $folder.FullName $newName
        if (Test-Path $newPath) {
            Write-Info "$newName already exists. Removing old file $($proj.Name)..."
            Remove-Item $proj.FullName -Force
        } else {
            Rename-Item -Path $proj.FullName -NewName $newName
            Write-Success "Renamed $($proj.Name) to $newName"
        }
    }
}

# 4. Content Replacement (Namespaces and Usings)
Write-Step "Replacing namespaces and usages in all files..."
$files = Get-ChildItem -Path $root -Include *.cs, *.cshtml, *.razor, *.json, *.xml, *.csproj, *.sln -Recurse | 
         Where-Object { $_.FullName -notmatch "bin\\|obj\\|\.git\\|\.vs\\" }

foreach ($file in $files) {
    $content = Get-Content $file.FullName -Raw
    $newContent = $content
    
    # Replace MyFashionAI -> GFits
    if ($newContent -match "MyFashionAI") {
        $newContent = $newContent -replace "MyFashionAI", "GFits"
    }
    
    # Replace AiAgents -> GFits
    if ($newContent -match "AiAgents") {
        $newContent = $newContent -replace "AiAgents", "GFits"
    }
    
    if ($content -ne $newContent) {
        $newContent | Set-Content $file.FullName
        Write-Info "Updated content in $($file.Name)"
    }
}

# 5. Clean up old empty folders
Write-Step "Checking for empty old directories..."
$oldFolders = @("AiAgents.StylistAgent", "AiAgents.Core", "AiAgents.StylistAgent.Infrastructure", "AiAgents.StylistAgent.Web")
foreach ($folderName in $oldFolders) {
    if (Test-Path $folderName) {
        # Check if empty or only contains empty subdirs
        # We'll just log availability. User can delete manually to be safe.
        Write-Info "Old folder found: $folderName. Please verify and delete if empty/unused."
    }
}

Write-Step "Done! Please run 'dotnet build' to verify."
