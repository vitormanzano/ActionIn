namespace ActionIn.Authentication.Application.Dtos;

public record EditAccountDto(
        string? Username,
        string? CurrentPassword,
        string? NewPassword);
