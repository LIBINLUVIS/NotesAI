namespace NoteAgent.DTOs;

public class ServiceResponseDto<T>
{
    public T Data { get; set; }
    public string Message { get; set; }
    public bool Success { get; set; }
}