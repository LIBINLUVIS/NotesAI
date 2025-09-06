using Google.Apis.Auth.OAuth2;
using Google.Apis.Docs.v1;
using Google.Apis.Docs.v1.Data;
using Google.Apis.Drive.v3;
using Google.Apis.Drive.v3.Data;
using Google.Apis.Services;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.EntityFrameworkCore;
using NoteAgent.Data;
using NoteAgent.DTOs;
using NoteAgent.Models;
using NoteAgent.Services.Interfaces;
using System.Net;
using System.Reflection.Metadata;
using Markdig;
using Markdig.Syntax;
using Range = Moq.Range;

namespace NoteAgent.Services
{
    public class NoteService: INoteService
    {
        //private readonly GoogleCredential _creadential;
        private readonly GoogleCredential _creadential;
        private readonly NoteAIDataContext _noteContext;
        public NoteService(GoogleCredential creadential,NoteAIDataContext context)
        {
            _creadential = creadential;
            _noteContext = context;
        }

        public async Task<ServiceResponseDto<string>> AddNote(string userName, string Content)
        {
            var creadential = GoogleCredential.FromAccessToken("");
            var docsService = new DocsService(new BaseClientService.Initializer
            {
                HttpClientInitializer = creadential,
                ApplicationName = "NotesAI"
            });
            
            var driveService = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = creadential,
                ApplicationName = "NotesAI"
            });

            //// Create a new Google Doc
            //var newDoc = new Google.Apis.Docs.v1.Data.Document { Title = $"NoteAI - {DateTime.UtcNow}" };
            //Google.Apis.Docs.v1.Data.Document createdDoc = await docsService.Documents.Create(newDoc).ExecuteAsync();
            //// create a new document and share with user
            //var docInfo = ShareDocwithUser(createdDoc.DocumentId, userName);

            // checking the user is having an not ended doc 
            var userDoc = await _noteContext.UserDocs.Where(x => x.UserName == userName && x.IsEnded == false).FirstOrDefaultAsync();
            if (userDoc != null)
            {
                // Step 1: Get the latest state of the document
                var document = await docsService.Documents.Get(userDoc.DocId).ExecuteAsync();
                int endIndex = 1; // default
                if (document.Body?.Content?.Count > 0)
                {
                    var lastElement = document.Body.Content[^1]; // ^1 = last element
                    endIndex = lastElement.EndIndex ?? endIndex;
                    Console.WriteLine(endIndex);
                }
                var requests = new List<Request>
            {
            new Request
            {
                InsertText = new InsertTextRequest
                {
                    Text = $"\n {Content} \n",
                    Location = new Location
                    {
                        Index = endIndex-1
                    }
                }
            }
            };

                var batchUpdateRequest = new BatchUpdateDocumentRequest { Requests = requests };
                try
                {
                    var response = await docsService.Documents.BatchUpdate(batchUpdateRequest, userDoc.DocId).ExecuteAsync();
                    return new ServiceResponseDto<string>
                    {
                        Data = userDoc.DocId,
                        Message = "Document created and updated successfully",
                        Success = true
                    };
                }
                catch (Exception ex)
                {
                    return new ServiceResponseDto<string>
                    {
                        Data = ex.Message,
                        Message = "Error in document creation and updation",
                        Success = false
                    };
                }
            }
            else
            {
                // Create a new Google Doc
                var newDoc1 = new Google.Apis.Docs.v1.Data.Document { Title = $"NoteAI - {DateTime.UtcNow}" };
                Google.Apis.Docs.v1.Data.Document createdDoc1 = await docsService.Documents.Create(newDoc1).ExecuteAsync();
                // create a new document and share with user
                var docInfo1 = ShareDocwithUser(createdDoc1.DocumentId, userName);


                // Step 1: Get the latest state of the document
                var document1 = await docsService.Documents.Get(createdDoc1.DocumentId).ExecuteAsync();
                int endIndex = 1; // default
                if (document1.Body?.Content?.Count > 0)
                {
                    var lastElement = document1.Body.Content[^1]; // ^1 = last element
                    endIndex = lastElement.EndIndex ?? endIndex;
                    Console.WriteLine(endIndex);
                }
                var requests = new List<Request>
            {
            new Request
            {
                InsertText = new InsertTextRequest
                {
                    Text = $"\n {Content} \n",
                    Location = new Location
                    {
                        Index = endIndex-1
                    }
                }
            }
            };

                var batchUpdateRequest = new BatchUpdateDocumentRequest { Requests = requests };
                try
                {
                    var response = await docsService.Documents.BatchUpdate(batchUpdateRequest, createdDoc1.DocumentId).ExecuteAsync();
                    // save the doc info to the database
                    var userDocObj = new UserDoc
                    {
                        DocId = createdDoc1.DocumentId,
                        CreatedOn = DateTime.UtcNow,
                        DocTitle = $"NoteAI - {DateTime.UtcNow}",
                        IsEnded = false,
                        UserName = userName,

                    };
                    await _noteContext.UserDocs.AddAsync(userDocObj);
                    await _noteContext.SaveChangesAsync();

                    return new ServiceResponseDto<string>
                    {
                        Data = createdDoc1.DocumentId,
                        Message = "Document created and updated successfully",
                        Success = true
                    };
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex);
                    return new ServiceResponseDto<string>
                    {
                        Data = ex.Message,
                        Message = "Error in document creation and updation",
                        Success = false
                    };
                }



            }



        }

        public async Task<ServiceResponseDto<string>> Add(int userId,string Content,string userName)
        {
            if (userId == 0)
                return null;
            var accessToken = await _noteContext.UserDetails.AsNoTracking().Where(user => user.UserId == userId).Select(u=>u.AccessToken)
                .FirstOrDefaultAsync();
            var userCredential = accessToken;
            var credential = GoogleCredential.FromAccessToken(userCredential);
            //intialize the doc and drive services
            var docsService = new DocsService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "NoteTaker App"
            });

            var driveService = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "NoteTaker App"
            });
            try
            {
                // checking the user is having an not ended doc 
                var userDoc = await _noteContext.UserDocs.Where(x => x.UserName == userName && x.IsEnded == false).FirstOrDefaultAsync();
                if (userDoc == null)
                {
                    
            //create a new google doc
            var fileMetadata = new Google.Apis.Drive.v3.Data.File
            {
                Name = "NoteAI - " + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss"),
                MimeType = "application/vnd.google-apps.document"
            };

            var request = driveService.Files.Create(fileMetadata);
            request.Fields = "id"; // We just need the doc ID

            var file = await request.ExecuteAsync();
            string documentId = file.Id;

            Console.WriteLine($"New Doc Created. Doc ID: {documentId}");
            
            //write content to the doc
            var textToInsert = Content;

            var insertRequest = new BatchUpdateDocumentRequest
            {
                Requests = new[]
                {
                    new Request
                    {
                        InsertText = new InsertTextRequest
                        {
                            Text =$"1. {textToInsert}" ,
                            Location = new Location
                            {
                                Index = 1 // Insert at start. To append, use doc end index.
                            }
                        }
                    }
                }
            };
            
            await docsService.Documents.BatchUpdate(insertRequest, documentId).ExecuteAsync();
            // save the doc info to the database
            var userDocObj = new UserDoc
            {
                DocId = documentId,
                CreatedOn = DateTime.UtcNow,
                DocTitle = $"NoteAI - {DateTime.UtcNow}",
                IsEnded = false,
                UserName = userName,
                ContentCount = 1
            };
            await _noteContext.UserDocs.AddAsync(userDocObj);
            await _noteContext.SaveChangesAsync();
                }
                else
                {
                    
                    var document = await docsService.Documents.Get(userDoc.DocId).ExecuteAsync();
                    var contentCount = await _noteContext.UserDocs.AsNoTracking()
                        .Where(x => x.DocId == document.DocumentId).Select(c=>c.ContentCount).FirstOrDefaultAsync();
                    
                    int endIndex = 1; // default
                    if (document.Body?.Content?.Count > 0)
                    {
                        var lastElement = document.Body.Content[^1]; // ^1 = last element
                        endIndex = lastElement.EndIndex ?? endIndex;
                        Console.WriteLine(endIndex);
                    }
                    var requests = new List<Request>
                    {
                        new Request
                        {
                            InsertText = new InsertTextRequest
                            {
                                Text = $"\n\n{contentCount+1}. {Content}\n",
                                Location = new Location
                                {
                                    Index = endIndex-1
                                }
                            }
                        }
                    };

                    var batchUpdateRequest = new BatchUpdateDocumentRequest { Requests = requests };
                    try
                    {
                        var response = await docsService.Documents.BatchUpdate(batchUpdateRequest, userDoc.DocId).ExecuteAsync();
                        var userDocObj = await _noteContext.UserDocs.Where(x=>x.DocId == userDoc.DocId && x.IsEnded==false).FirstOrDefaultAsync();
                        userDocObj.ContentCount += 1;
                        userDocObj.UpdatedOn = DateTime.UtcNow;
                        await _noteContext.SaveChangesAsync();
                        return new ServiceResponseDto<string>
                        {
                            Data = userDoc.DocId,
                            Message = "Document created and updated successfully",
                            Success = true
                        };
                    }
                    catch (Exception ex)
                    {
                        return new ServiceResponseDto<string>
                        {
                            Data = ex.Message,
                            Message = "Error in document creation and updation",
                            Success = false
                        };
                    }
                }

            
            return new ServiceResponseDto<string>
            {
                Data = "",
                Message = "Note Added Successfully",
                Success = true
            };
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);
                return new ServiceResponseDto<string>
                {
                   Data = ex.Message,
                   Message = "Error in document creation and updation",
                   Success = false
                };
            }

        }

        public async Task<ServiceResponseDto<string>> EndNote(string userName)
        {
            try
            {
                var userDocObj = await _noteContext.UserDocs.Where(x => x.UserName == userName && x.IsEnded==false).FirstOrDefaultAsync();
                if (userDocObj != null)
                {
                    userDocObj.IsEnded = true;
                    userDocObj.UpdatedOn = DateTime.UtcNow;
                    await _noteContext.SaveChangesAsync();
                }

                return new ServiceResponseDto<string>
                {
                    Data = userDocObj.DocId,
                    Message = "Document ended successfully",
                    Success = true
                };
            }catch(Exception ex)
            {
                return new ServiceResponseDto<string>
                {
                    Data = null,
                    Message = ex.Message,
                    Success = false
                };
            }
        }

        public async Task<ServiceResponseDto<bool>> GetNoteStatus(string userName)
        {
            bool isNoteEnded = await _noteContext.UserDocs.Where(x => x.UserName == userName && x.IsEnded == false)
                .AnyAsync();
            if (isNoteEnded)
            {
                return new ServiceResponseDto<bool>
                {
                    Data = true,
                    Message = "User not Ended the Note",
                    Success = true
                };
            }
            else
            {
                return new ServiceResponseDto<bool>
                {
                    Data = false,
                    Message = "User Ended the Note",
                    Success = true
                };
            }
        }

        public async Task<ServiceResponseDto<byte[]>> DownloadGoogleDoc(string docId,int userId)
        {
            try
            {
                var url = $"https://docs.google.com/document/d/{docId}/export?format=docx";
                var accessToken = await _noteContext.UserDetails.AsNoTracking().Where(user => user.UserId == userId).Select(u=>u.AccessToken)
                    .FirstOrDefaultAsync();
                /*var userCredential = accessToken;
                var credential = GoogleCredential.FromAccessToken(userCredential);*/
                using var httpClient = new HttpClient();
                httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");
                var response = await httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                    return new ServiceResponseDto<byte[]>
                    {
                        Data = null,
                        Message = "Error in fetching the google document",
                        Success = false
                    };

                var content = await response.Content.ReadAsByteArrayAsync();

                // ✅ Return as file, not wrapped in DTO
                /*return File(content, "application/pdf", $"document-{docId}.pdf");*/
                return new ServiceResponseDto<byte[]>
                {
                   Data = content,
                   Message = "Document exported successfully!",
                   Success = true
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponseDto<byte[]>
                {
                  Data = null,
                  Message = "Server Error",
                  Success = false
                };
            }
        }

        private async Task ShareDocwithUser(string docId,string userName)
        {
            var driveService = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = _creadential,
                ApplicationName = "NotesAI"
            });

            // Share the document with a specific email
            var permission = new Permission
            {
                Type = "user",
                Role = "writer",
                EmailAddress = userName // TODO: Replace with actual user email
            };

            await driveService.Permissions.Create(permission, docId).ExecuteAsync();

        }
    }
}
