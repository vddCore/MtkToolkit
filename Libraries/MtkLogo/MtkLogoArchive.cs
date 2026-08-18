namespace MtkLogo;

using System.IO.Compression;

public class MtkLogoArchive : IDisposable, IAsyncDisposable
{
    private readonly Stream _underlyingStream;
    private readonly long _baseAddress = 0;
    
    public MtkLogoHeader Header { get; } = new();

    public MtkLogoArchive()
    {
        _underlyingStream = new MemoryStream();
    }
    
    public MtkLogoArchive(string fileName)
        : this(new FileStream(fileName, FileMode.Open, FileAccess.ReadWrite, FileShare.Read))
    {
    }
    
    public MtkLogoArchive(byte[] data) 
        : this(new MemoryStream(data))
    {
    }
    
    public MtkLogoArchive(Stream stream)
    {
        _underlyingStream = stream;
        _baseAddress = stream.Position;
        
        Header = new MtkLogoHeader(stream);
    }

    public Stream OpenBitmap(int slot, bool decompress)
    {
        EnsureBitmapIdInRange(slot);
        
        var compressedSize = (int)GetCompressedBitmapSize(slot);
        var outStream = new MemoryStream();
        
        if (decompress)
        {
            _underlyingStream.Seek(
                _baseAddress + Header.OffsetDirectory[slot], 
                SeekOrigin.Begin
            );

            using (var zlibStream = new ZLibStream(_underlyingStream, CompressionMode.Decompress))
            {
                zlibStream.CopyTo(
                    outStream,
                    compressedSize
                );
            }
        }
        else
        {
            _underlyingStream.CopyTo(
                outStream,
                compressedSize
            );
        }
        
        outStream.Position = 0;
        return outStream;
    }

    public uint GetCompressedBitmapSize(int slot)
    {
        EnsureBitmapIdInRange(slot);

        return slot == Header.BitmapCount - 1
            ? Header.TotalDataSize - Header.OffsetDirectory[slot]
            : Header.OffsetDirectory[slot + 1] - Header.OffsetDirectory[slot];
    }

    private void EnsureBitmapIdInRange(int slot)
    {
        if (slot < 0 || slot >= Header.BitmapCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(slot),
                "Image slot ID out of range."
            );
        }
    }

    public void Dispose()
        => _underlyingStream.Dispose();

    public async ValueTask DisposeAsync()
        => await _underlyingStream.DisposeAsync();
}