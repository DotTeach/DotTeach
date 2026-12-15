using DotTeach.Domain.Entities; namespace DotTeach.Application.Interfaces; public interface IJwtTokenGenerator { string GenerateToken(User user); }
