using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Routing.Constraints;

namespace WebCompositionService.Server.DTOModel
{
    public class CursorResult<T>
    {
        public List<T> Items { get; set; } = new();
        public string? NextCursor { get; set; }
        public bool HasMore { get; set; }
        public int TotalCount { get; set; }
    }
    public class HistoryResult<T>
    {
        public List<T> Items { get; set; } = new();
        public Period period { get; set; }
        public class Period
        {
            public DateTime? From {get; set;}
            public DateTime? To {get; set;}
        }
    }
    public class TourniquestListDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public int QuantityRemainder { get; set; }
        public int QuantityWires { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime LastModified { get; set; }
        public string Status { get; set; } = string.Empty;
        public int QuantityCar {get; set;}
        public int QuantityProduct {get; set;}
        public double Cell {get; set;}
        public Guid Version {get; set;}
    }
    public class TourniquestHistoryDto
    {
        public int Id { get; set; }
        public string TourniquestName { get; set; } = string.Empty;
        public string OperationType { get; set; } = string.Empty; // "create", "add", "remove", "update_wires"
        public int Quantity { get; set; }
        public string? OldVersion { get; set; }
        public string? NewVersion { get; set; }
        public DateTime OccurredAt { get; set; }
        public string? UserName { get; set; }
        public double CompositionCell {get; set;}
    }
    public class CreateTourniquestRequest
    {
        public Guid UserId{get; set;}

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("quantity")]
        public int Quantity { get; set; }

        [JsonPropertyName("cell")]
        public double Cell { get; set; }
    }

    public class UpdateTourniqiestRequest
    {
        public Guid UserId { get; set; }
        public string? Name { get; set; }
        public int Quantity { get; set; }
        public Guid ExpectedVersion { get; set; }
    }

    public class TourniquestResponse
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public TourniquestData? Data { get; set; }
        public string? ErrorMessage { get; set; }
        public string? ErrorCode { get; set; }

        public class TourniquestData
        {
            public int Id { get; set; }
            public string? Name { get; set; }
            public int QuantityProduct { get; set; }
            public int QuantityWires { get; set; }
            public DateTime DateTime { get; set; }
            public int QuantityRemainder { get; set; }
            public int QuantityCar { get; set; }
            public CompositionInfo? Composition { get; set; }
            public Guid Version { get; set; }
            public class CompositionInfo
            {
                public double Name { get; set; }
            }
        }
    }
    public class CompositionResponse
    {
        public bool Success { get; set; }
        public string? Message { get; set; }
        public CompositionData? data { get; set; }

        public class CompositionData
        {
            public double Name { get; set; }
            public string? NameTourniquest { get; set; }
        }
    }

    public class RegisterRequest
    {
        public string NikName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Email {get; set;} = string.Empty;
        public string UserName {get; set;}
    }
    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
    public class RefreshTokenRequest
    {
        public string RefreshToken { get; set; } = string.Empty;
    }
    public class AuthResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string USerId { get; set; } 
        public string NikName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string? AccessToken{get; set;}
        public string? RefreshToken{get; set;}
        public TokenResponse? Tokens { get; set; }
        public static AuthResponse Ok(string accessToken, string refreshToken, string fullName) =>
            new AuthResponse
            {
                Success = true,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                FullName = fullName
            };
        public static AuthResponse Failure(string message) => new AuthResponse
        {
            Success = false,
            Message = message
        };
        public class TokenResponse
        {
            public string AccessToken { get; set; } = string.Empty;
            public string RefreshToken { get; set; } = string.Empty;
            public int ExpiresIn { get; set; }
        }
    }
}
