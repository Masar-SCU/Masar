namespace Masar.Api.Contracts;

public record RegisterRequest(string Email, string Password, int AcademicYear);
public record LoginRequest(string Email, string Password);
public record VerifyEmailRequest(string Token);
public record ResendVerificationRequest(string Email);
public record ForgotPasswordRequest(string Email);
public record ResetPasswordRequest(string Token, string NewPassword);
public record ChangePasswordRequest(string CurrentPassword, string NewPassword);
public record DeleteAccountRequest(string Password);

/// <summary>Login/refresh body (contract §4). The refresh token travels only in the HttpOnly cookie.</summary>
public record AuthTokenResponse(string AccessToken, int ExpiresIn, string Role);
