using Google.Apis.Auth.OAuth2;
using Google.Apis.Docs.v1;
using Google.Apis.Docs.v1.Data;
using Google.Apis.Drive.v3;
using Google.Apis.Drive.v3.Data;
using Google.Apis.Services;
using Microsoft.EntityFrameworkCore;
using NoteAgent.Data;
using NoteAgent.DTOs;
using NoteAgent.Models;
using NoteAgent.Services.Interfaces;
using System.Text.RegularExpressions;
using System.Text.Json;

namespace NoteAgent.Services
{
    public class NoteService: INoteService
    {
        //private readonly GoogleCredential _creadential;
        private readonly GoogleCredential _creadential;
        private readonly NoteAIDataContext _noteContext;
        private readonly List<(Regex regex, string replacement)> _markdownRegexPatterns = new();

        public NoteService(GoogleCredential creadential,NoteAIDataContext context)
        {
            _creadential = creadential;
            _noteContext = context;
        }

        private void LoadMarkdownRegexPatterns()
        {
            var regexFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Env", "markdown_regex.json");
            if (!System.IO.File.Exists(regexFilePath))
            {
                _markdownRegexPatterns.Clear();
                return;
            }
            var json = System.IO.File.ReadAllText(regexFilePath);
            var patterns = JsonSerializer.Deserialize<List<MarkdownRegexPattern>>(json);
            if (patterns != null)
                _markdownRegexPatterns.AddRange(patterns.Select(p => (new Regex(@p.Pattern, RegexOptions.Multiline), p.Replacement)));
        }

        private string ConvertMarkdownToHtml(string markdown)
        {
            if (_markdownRegexPatterns.Count == 0)
                LoadMarkdownRegexPatterns();
                
            string html = markdown;
            foreach (var (regex, replacement) in _markdownRegexPatterns)
            {
                html = regex.Replace(html, replacement);
            }
            // Wrap list items in <ul> if any <li> present
            if (html.Contains("<li>", StringComparison.Ordinal))
                html = Regex.Replace(html, "(<li>.*?</li>)", "<ul>$1</ul>", RegexOptions.Singleline);
            return html;
        }

        private class MarkdownRegexPattern
        {
            public string Pattern { get; set; } = string.Empty;
            public string Replacement { get; set; } = string.Empty;
        }

        private class MarkdownSection
        {
            public string Text { get; init; } = string.Empty;
            public string Style { get; init; } = string.Empty;
            public int StartIndex { get; init; }
            public int EndIndex { get; init; }
        }

        private List<Request> CreateMarkdownFormatRequests(string content, int startIndex)
        {
            var requests = new List<Request>();
            var sections = new List<MarkdownSection>();

            // Headers (e.g., # Heading 1, ## Heading 2)
            var headerPattern = @"^(#{1,6})\s+(.+)$";
            var matches = Regex.Matches(content, headerPattern, RegexOptions.Multiline);
            foreach (Match match in matches)
            {
                var level = match.Groups[1].Length;
                var headerText = match.Groups[2].Value;
                var headerStart = startIndex + content.IndexOf(match.Value, StringComparison.Ordinal);
                
                sections.Add(new MarkdownSection
                {
                    Text = headerText,
                    StartIndex = headerStart + match.Groups[1].Length + 1,
                    EndIndex = headerStart + match.Value.Length,
                    Style = $"HEADING_{level}"
                });

                content = content.Replace(match.Value, new string(' ', match.Value.Length), StringComparison.Ordinal);
            }

            // Bold (e.g., **text**)
            var boldPattern = @"\*\*(.*?)\*\*";
            matches = Regex.Matches(content, boldPattern);
            foreach (Match match in matches)
            {
                var boldText = match.Groups[1].Value;
                var textStart = startIndex + content.IndexOf(match.Value, StringComparison.Ordinal) + 2;
                
                sections.Add(new MarkdownSection
                {
                    Text = boldText,
                    StartIndex = textStart,
                    EndIndex = textStart + boldText.Length,
                    Style = "BOLD"
                });
            }

            // Italic (e.g., *text*)
            var italicPattern = @"(?<!\*)\*(?!\*)(.+?)(?<!\*)\*(?!\*)";
            matches = Regex.Matches(content, italicPattern);
            foreach (Match match in matches)
            {
                var italicText = match.Groups[1].Value;
                var textStart = startIndex + content.IndexOf(match.Value, StringComparison.Ordinal) + 1;
                
                sections.Add(new MarkdownSection
                {
                    Text = italicText,
                    StartIndex = textStart,
                    EndIndex = textStart + italicText.Length,
                    Style = "ITALIC"
                });
            }

            foreach (var section in sections)
            {
                var request = new Request();
                
                if (section.Style.StartsWith("HEADING_", StringComparison.Ordinal))
                {
                    var level = int.Parse(section.Style.AsSpan(8), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture);
                    request.UpdateParagraphStyle = new UpdateParagraphStyleRequest
                    {
                        ParagraphStyle = new ParagraphStyle
                        {
                            NamedStyleType = $"HEADING_{level}",
                            SpaceAbove = new Dimension { Magnitude = 10, Unit = "PT" },
                            SpaceBelow = new Dimension { Magnitude = 10, Unit = "PT" }
                        },
                        Fields = "namedStyleType,spaceAbove,spaceBelow",
                        Range = new Google.Apis.Docs.v1.Data.Range
                        {
                            StartIndex = section.StartIndex,
                            EndIndex = section.EndIndex
                        }
                    };
                }
                else if (section.Style is "BOLD" or "ITALIC")
                {
                    request.UpdateTextStyle = new UpdateTextStyleRequest
                    {
                        TextStyle = new TextStyle
                        {
                            Bold = section.Style == "BOLD",
                            Italic = section.Style == "ITALIC"
                        },
                        Fields = section.Style.ToLower(),
                        Range = new Google.Apis.Docs.v1.Data.Range
                        {
                            StartIndex = section.StartIndex,
                            EndIndex = section.EndIndex
                        }
                    };
                }

                requests.Add(request);
            }

            return requests;
        }

        public async Task<ServiceResponseDto<string>> AddNote(string userName, string content)
        {
            try
            {
                var credential = GoogleCredential.FromAccessToken("");
                var docsService = new DocsService(new BaseClientService.Initializer
                {
                    HttpClientInitializer = credential,
                    ApplicationName = "NotesAI"
                });

                var userDoc = await _noteContext.UserDocs
                    .Where(x => x.UserName == userName && x.IsEnded == false)
                    .FirstOrDefaultAsync();

                if (userDoc != null)
                {
                    var document = await docsService.Documents.Get(userDoc.DocId).ExecuteAsync();
                    int endIndex = 1;
                    if (document?.Body?.Content?.Count > 0)
                    {
                        var lastElement = document.Body.Content[^1];
                        endIndex = lastElement.EndIndex ?? endIndex;
                    }

                    string htmlContent = ConvertMarkdownToHtml(content);
                    var requests = new List<Request>
                    {
                        new Request
                        {
                            InsertText = new InsertTextRequest
                            {
                                Text = $"\n {htmlContent} \n",
                                Location = new Location { Index = endIndex - 1 }
                            }
                        }
                    };

                    var batchUpdateRequest = new BatchUpdateDocumentRequest { Requests = requests };
                    await docsService.Documents.BatchUpdate(batchUpdateRequest, userDoc.DocId).ExecuteAsync();
                    return new ServiceResponseDto<string>
                    {
                        Data = userDoc?.DocId ?? string.Empty,
                        Message = "Document updated successfully",
                        Success = true
                    };
                }

                var newDoc = new Document { Title = $"NoteAI - {DateTime.UtcNow:yyyyMMdd_HHmmss}" };
                var createdDoc = await docsService.Documents.Create(newDoc).ExecuteAsync();
                
                if (createdDoc?.DocumentId == null)
                    throw new InvalidOperationException("Failed to create document");

                // Share document with user
                await ShareDocwithUser(createdDoc.DocumentId, userName);

                var convertedContent = ConvertMarkdownToHtml(content);
                var initialRequests = new List<Request>
                {
                    new Request
                    {
                        InsertText = new InsertTextRequest
                        {
                            Text = $"\n {convertedContent} \n",
                            Location = new Location { Index = 1 }
                        }
                    }
                };

                var initialBatchUpdate = new BatchUpdateDocumentRequest { Requests = initialRequests };
                await docsService.Documents.BatchUpdate(initialBatchUpdate, createdDoc.DocumentId).ExecuteAsync();

                var userDocObj = new UserDoc
                {
                    DocId = createdDoc.DocumentId,
                    CreatedOn = DateTime.UtcNow,
                    DocTitle = newDoc.Title ?? $"NoteAI - {DateTime.UtcNow:yyyyMMdd_HHmmss}",
                    IsEnded = false,
                    UserName = userName,
                    ContentCount = 1
                };
                await _noteContext.UserDocs.AddAsync(userDocObj);
                await _noteContext.SaveChangesAsync();

                return new ServiceResponseDto<string>
                {
                    Data = createdDoc.DocumentId,
                    Message = "Document created successfully",
                    Success = true
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponseDto<string>
                {
                    Data = string.Empty,
                    Message = $"Error: {ex.Message}",
                    Success = false
                };
            }
        }

        public async Task<ServiceResponseDto<string>> Add(int userId, string content, string userName)
        {
            if (userId == 0)
                return new ServiceResponseDto<string> 
                { 
                    Success = false, 
                    Message = "Invalid user ID",
                    Data = string.Empty 
                };

            var accessToken = await _noteContext.UserDetails.AsNoTracking()
                .Where(user => user.UserId == userId)
                .Select(u => u.AccessToken)
                .FirstOrDefaultAsync();

            var credential = GoogleCredential.FromAccessToken(accessToken);
            var docsService = new DocsService(new BaseClientService.Initializer
            {
                HttpClientInitializer = credential,
                ApplicationName = "NoteTaker App"
            });

            try
            {
                var userDoc = await _noteContext.UserDocs
                    .Where(x => x.UserName == userName && x.IsEnded == false)
                    .FirstOrDefaultAsync();

                if (userDoc == null)
                {
                    // Create new document
                    var newDoc = new Document { Title = $"NoteAI - {DateTime.UtcNow:yyyyMMdd_HHmmss}" };
                    var createdDoc = await docsService.Documents.Create(newDoc).ExecuteAsync();
                    string documentId = createdDoc.DocumentId;

                    // Prepare text insertion with numbering
                    var insertText = $"1. {content}\n";
                    var requests = new List<Request>
                    {
                        new Request
                        {
                            InsertText = new InsertTextRequest
                            {
                                Text = insertText,
                                Location = new Location { Index = 1 }
                            }
                        }
                    };

                    // Add Markdown formatting requests
                    requests.AddRange(CreateMarkdownFormatRequests(content, 3)); // 3 is the offset for "1. "

                    var batchUpdateRequest = new BatchUpdateDocumentRequest { Requests = requests };
                    await docsService.Documents.BatchUpdate(batchUpdateRequest, documentId).ExecuteAsync();

                    // Save to database
                    var userDocObj = new UserDoc
                    {
                        DocId = documentId,
                        CreatedOn = DateTime.UtcNow,
                        DocTitle = newDoc.Title,
                        IsEnded = false,
                        UserName = userName,
                        ContentCount = 1
                    };
                    await _noteContext.UserDocs.AddAsync(userDocObj);
                    await _noteContext.SaveChangesAsync();

                    return new ServiceResponseDto<string>
                    {
                        Data = documentId,
                        Message = "Document created with formatted content",
                        Success = true
                    };
                }
                else
                {
                    var document = await docsService.Documents.Get(userDoc.DocId).ExecuteAsync();
                    var contentCount = await _noteContext.UserDocs.AsNoTracking()
                        .Where(x => x.DocId == document.DocumentId)
                        .Select(c => c.ContentCount)
                        .FirstOrDefaultAsync();

                    int endIndex = 1;
                    if (document.Body?.Content?.Count > 0)
                    {
                        var lastElement = document.Body.Content[^1];
                        endIndex = lastElement.EndIndex ?? endIndex;
                    }

                    // Prepare text insertion with numbering
                    var insertText = $"\n\n{contentCount + 1}. {content}\n";
                    var requests = new List<Request>
                    {
                        new Request
                        {
                            InsertText = new InsertTextRequest
                            {
                                Text = insertText,
                                Location = new Location { Index = endIndex - 1 }
                            }
                        }
                    };

                    // Calculate the starting index for formatting
                    // Account for newlines and numbering
                    var formatStartIndex = endIndex + 2 + (contentCount + 1).ToString().Length + 2;
                    requests.AddRange(CreateMarkdownFormatRequests(content, formatStartIndex));

                    var batchUpdateRequest = new BatchUpdateDocumentRequest { Requests = requests };
                    await docsService.Documents.BatchUpdate(batchUpdateRequest, userDoc.DocId).ExecuteAsync();

                    // Update document metadata
                    var userDocObj = await _noteContext.UserDocs
                        .Where(x => x.DocId == userDoc.DocId && x.IsEnded == false)
                        .FirstOrDefaultAsync();
                    if (userDocObj != null)
                    {
                        userDocObj.ContentCount += 1;
                        userDocObj.UpdatedOn = DateTime.UtcNow;
                        await _noteContext.SaveChangesAsync();
                    }

                    return new ServiceResponseDto<string>
                    {
                        Data = userDoc.DocId,
                        Message = "Document updated with formatted content",
                        Success = true
                    };
                }
            }
            catch (Exception ex)
            {
                return new ServiceResponseDto<string>
                {
                    Data = ex.Message,
                    Message = "Error processing document",
                    Success = false
                };
            }

        }

        public async Task<ServiceResponseDto<bool>> GetNoteStatus(string userName)
        {
            bool? isNoteEnded = await _noteContext.UserDocs
                .Where(x => x.UserName == userName && x.IsEnded == false)
                .AnyAsync();

            return new ServiceResponseDto<bool>
            {
                Data = isNoteEnded ?? false,
                Message = isNoteEnded == true ? "User not Ended the Note" : "User Ended the Note",
                Success = true
            };
        }

        public async Task<ServiceResponseDto<string>> EndNote(string userName)
        {
            try
            {
                var userDocObj = await _noteContext.UserDocs
                    .Where(x => x.UserName == userName && x.IsEnded == false)
                    .FirstOrDefaultAsync();
                
                if (userDocObj == null)
                    return new ServiceResponseDto<string>
                    {
                        Data = string.Empty,
                        Message = "No active document found",
                        Success = false
                    };

                userDocObj.IsEnded = true;
                userDocObj.UpdatedOn = DateTime.UtcNow;
                await _noteContext.SaveChangesAsync();

                return new ServiceResponseDto<string>
                {
                    Data = userDocObj.DocId ?? string.Empty,
                    Message = "Document ended successfully",
                    Success = true
                };
            }
            catch (Exception ex)
            {
                return new ServiceResponseDto<string>
                {
                    Data = string.Empty,
                    Message = ex.Message,
                    Success = false
                };
            }
        }

        public async Task<ServiceResponseDto<byte[]>> DownloadGoogleDoc(string docId, int userId)
        {
            try
            {
                var accessToken = await _noteContext.UserDetails.AsNoTracking()
                    .Where(user => user.UserId == userId)
                    .Select(u => u.AccessToken)
                    .FirstOrDefaultAsync();

                if (string.IsNullOrEmpty(accessToken))
                    return new ServiceResponseDto<byte[]>
                    {
                        Data = new byte[0],
                        Message = "User not authorized",
                        Success = false
                    };

                var url = $"https://docs.google.com/document/d/{docId}/export?format=docx";
                using var httpClient = new HttpClient();
                httpClient.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");
                var response = await httpClient.GetAsync(url);

                if (!response.IsSuccessStatusCode)
                    return new ServiceResponseDto<byte[]>
                    {
                        Data = new byte[0],
                        Message = "Error fetching document",
                        Success = false
                    };

                var content = await response.Content.ReadAsByteArrayAsync();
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
                    Data = new byte[0],
                    Message = $"Server Error: {ex.Message}",
                    Success = false
                };
            }
        }

        private async Task ShareDocwithUser(string docId, string userName)
        {
            if (string.IsNullOrEmpty(docId) || string.IsNullOrEmpty(userName))
                return;

            var driveService = new DriveService(new BaseClientService.Initializer
            {
                HttpClientInitializer = _creadential,
                ApplicationName = "NotesAI"
            });

            var permission = new Permission
            {
                Type = "user",
                Role = "writer",
                EmailAddress = userName
            };

            await driveService.Permissions.Create(permission, docId).ExecuteAsync();

        }
    }
}
