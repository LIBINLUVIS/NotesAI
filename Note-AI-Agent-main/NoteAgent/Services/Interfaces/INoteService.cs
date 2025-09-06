using NoteAgent.DTOs;

namespace NoteAgent.Services.Interfaces
{
    public interface INoteService
    {
        Task<ServiceResponseDto<string>> AddNote(string userName,string Content);
        Task<ServiceResponseDto<string>> EndNote(string userName);
        Task<ServiceResponseDto<string>> Add(int userId,string Content,string userName);
        Task<ServiceResponseDto<bool>> GetNoteStatus(string userName);
        Task<ServiceResponseDto<byte[]>> DownloadGoogleDoc(string docId,int userId);
    }
}
