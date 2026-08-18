namespace MtkLogo;

using System.Text;

public class MtkLogoHeader
{
    private readonly List<uint> _offsetDirectory = [];
    
    public uint BitmapCount { get; set; }
    public uint TotalDataSize { get; set; }
    public IReadOnlyList<uint> OffsetDirectory => _offsetDirectory;
    
    public uint HeaderSize 
        => (uint)(sizeof(uint) * 3 + sizeof(uint) * _offsetDirectory.Count);
    
    public MtkLogoHeader()
    {
    }
    
    public MtkLogoHeader(Stream stream)
    {
        using var reader = new BinaryReader(
            stream,
            Encoding.UTF8,
            true
        );
        
        BitmapCount = reader.ReadUInt32();
        TotalDataSize = reader.ReadUInt32();

        for (var i = 0; i < BitmapCount; i++)
        {
            _offsetDirectory.Add(
                reader.ReadUInt32()
            );
        }
    }

    public int AddOffset(uint offset, int index = -1)
    {
        if (index < 0)
        {
            _offsetDirectory.Add(offset);
            return _offsetDirectory.Count - 1;
        }
        else
        {
            _offsetDirectory.Insert(index, offset);
            return index;
        }
    }

    public bool RemoveOffset(int index, out uint removedOffset)
    {
        removedOffset = uint.MaxValue;

        if (index < 0)
            return false;

        if (index >= _offsetDirectory.Count)
            return false;
        
        removedOffset = _offsetDirectory[index];
        
        _offsetDirectory.RemoveAt(index);
        return true;
    }

    public void Write(Stream stream)
    {
        using var bw = new BinaryWriter(stream, Encoding.UTF8, true);

        bw.Write(BitmapCount);
        bw.Write(TotalDataSize);
        
        foreach (var offset in _offsetDirectory)
        {
            bw.Write(offset);    
        }
    }

    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Mediatek Logo Archive {{");
        sb.AppendLine($"  Bitmaps in archive: {BitmapCount}");
        sb.AppendLine($"  Total archive size: {TotalDataSize} bytes");
        sb.AppendLine($"  Bitmap directory: {{");
        for (var i = 0; i < _offsetDirectory.Count; i++)
        {
            sb.AppendLine($"    {i:D2}: 0x{_offsetDirectory[i]:X8}");
        }

        sb.AppendLine($"  }}");
        sb.AppendLine($"}}");
        
        return sb.ToString();
    }
}