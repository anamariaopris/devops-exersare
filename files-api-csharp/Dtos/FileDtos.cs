namespace FilesApi.Dtos;

public record UploadedFileResponse(string Name, long SizeBytes, string ContentType, DateTime ModifiedAt);

public record FileItemResponse(string Name, long SizeBytes, DateTime ModifiedAt);

public record FileListResponse(string Path, int Count, long TotalBytes, IEnumerable<FileItemResponse> Items);
