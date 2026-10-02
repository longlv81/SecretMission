using System.Runtime.CompilerServices;

// Cho phép test truy cập thành viên internal của SecretMission.Gameplay (CLAUDE.md mục 3.7).
[assembly: InternalsVisibleTo("SecretMission.Tests.EditMode")]
[assembly: InternalsVisibleTo("SecretMission.Tests.PlayMode")]
