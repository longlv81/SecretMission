# SecretMission — cấu hình Git cục bộ cho mỗi máy (chạy 1 lần sau khi clone).
#   powershell -ExecutionPolicy Bypass -File Tools/setup-git.ps1
#   powershell -ExecutionPolicy Bypass -File Tools/setup-git.ps1 -EditorPath "D:\Unity\Hub\Editor\6000.6.0f1\Editor"
#
# - Bật Git LFS cho repo
# - Đăng ký merge driver "unityyamlmerge" (Smart Merge) mà .gitattributes tham chiếu
param(
    [string]$EditorPath
)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
Set-Location $repoRoot

git lfs install --local | Out-Null
Write-Host "[setup-git] Git LFS: OK"

if (-not $EditorPath) {
    $versionLine = Select-String -Path 'ProjectSettings/ProjectVersion.txt' -Pattern '^m_EditorVersion:\s*(\S+)'
    $version = $versionLine.Matches[0].Groups[1].Value

    # Vị trí cài đặt Unity Hub phổ biến; thêm vào đây nếu máy bạn dùng đường dẫn khác.
    $candidates = @(
        "$env:ProgramFiles\Unity\Hub\Editor\$version\Editor",
        "C:\Unity\Hub\Editor\$version\Editor",
        "D:\Unity\Hub\Editor\$version\Editor",
        "E:\Unity\Hub\Editor\$version\Editor"
    )
    $EditorPath = $candidates | Where-Object { Test-Path (Join-Path $_ 'Data\Tools\UnityYAMLMerge.exe') } | Select-Object -First 1

    if (-not $EditorPath) {
        Write-Error "[setup-git] Không tìm thấy Unity $version. Chạy lại với -EditorPath `"<thư mục Editor>`"."
    }
}

$yamlMerge = (Join-Path $EditorPath 'Data\Tools\UnityYAMLMerge.exe') -replace '\\', '/'
if (-not (Test-Path $yamlMerge)) {
    Write-Error "[setup-git] Không thấy $yamlMerge"
}

git config --local merge.unityyamlmerge.name 'Unity SmartMerge (UnityYAMLMerge)'
git config --local merge.unityyamlmerge.driver "'$yamlMerge' merge -h -p --force %O %B %A %A"
git config --local merge.unityyamlmerge.recursive binary
Write-Host "[setup-git] UnityYAMLMerge: $yamlMerge"
Write-Host "[setup-git] Hoàn tất."
