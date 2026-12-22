internal interface IFileSystem
{
    void DeleteFile(string path);
    bool FileExists(string path);
    DateTimeOffset LastWriteTimeUtc(string path);
    Task WriteAllTextAsync(string path, string contents);
}
