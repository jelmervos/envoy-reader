internal class FileSystem : IFileSystem
{
    public void DeleteFile(string path) => File.Delete(path);

    public bool FileExists(string path) => File.Exists(path);

    public DateTimeOffset LastWriteTimeUtc(string path) => new(File.GetLastWriteTimeUtc(path), TimeSpan.Zero);

    public Task WriteAllTextAsync(string path, string contents) => File.WriteAllTextAsync(path, contents);
}
