using Microsoft.AspNetCore.Authorization;

namespace EduNation.API.Security;

public sealed record PermissionRequirement(string PermissionCode) : IAuthorizationRequirement;
