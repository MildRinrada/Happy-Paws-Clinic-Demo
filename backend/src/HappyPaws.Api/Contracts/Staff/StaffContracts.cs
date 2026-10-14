namespace HappyPaws.Api.Contracts.Staff;

/// <summary>
/// <c>PUT /staff/members/{id}/public-profile</c>. The whole profile; a field left out is cleared.
/// Extension, § 10.
/// </summary>
public sealed record ReplacePublicProfileRequest(
    string? JobTitle = null,
    string? Specialty = null,
    string? Bio = null,
    string? PhotoPath = null,
    int? CareerStartYear = null,
    bool ShowOnWebsite = false);

/// <summary>
/// <c>POST /staff/members/{id}/public-profile/photo</c> — the photo about to be sent. Extension, § 32.
/// <code>{ "content_type": "image/jpeg", "size_bytes": 482113 }</code>
/// </summary>
public sealed record StaffPhotoRequest(string? ContentType = null, long SizeBytes = 0);

/// <summary><c>POST /staff/roles</c> — "สร้าง role พร้อมชุด scope".</summary>
public sealed record CreateRoleRequest(string Name, IReadOnlyList<string> Scopes);

/// <summary>
/// <c>PUT /staff/roles/{id}/permissions</c> — "แทนที่ทั้งชุด · ตรวจ scope ที่ไม่มีจริง". The role's
/// scopes as they should be afterwards, not a list of changes.
/// </summary>
public sealed record ReplaceRolePermissionsRequest(IReadOnlyList<string> Scopes);
