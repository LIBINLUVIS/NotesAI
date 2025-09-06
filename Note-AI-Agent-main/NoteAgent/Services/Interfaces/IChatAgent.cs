using NoteAgent.DTOs;

namespace NoteAgent.Services.Interfaces;

public interface IChatAgent
{
    Task<ServiceResponseDto<string>> chat(string prompt);
}