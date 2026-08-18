namespace MtkImage;

public sealed class MtkPartition : IDisposable, IAsyncDisposable
{
    public long Offset { get; }
    public MtkPartitionDescriptor Descriptor { get; }
    public Stream Data { get; }

    public bool Disposed { get; private set; }

    public MtkPartition(MtkPartitionDescriptor descriptor, byte[] data)
    {
        Descriptor = descriptor;
        Data = new MemoryStream(data);
    }

    public MtkPartition(Stream stream, bool allowPartialRead = false)
    {
        Offset = stream.Position;
        Descriptor = new MtkPartitionDescriptor(stream);

        var data = new byte[Descriptor.ExtendedDataSize];
        if (stream.Read(data, 0, data.Length) != data.Length && !allowPartialRead)
        {
            throw new InvalidDataException("Could not fully read partition data.");
        }
        
        Data = new MemoryStream(data);
    }
    
    public void Write(Stream stream, bool align = true, bool skipDescriptor = false)
    {
        if (Disposed)
        {
            throw new ObjectDisposedException(nameof(MtkPartition));
        }

        if (!skipDescriptor)
        {
            Descriptor.Write(stream);
        }

        Data.CopyTo(stream);
        
        while (stream.Position % Descriptor.Alignment != 0)
            stream.WriteByte(0);
        
        Data.Position = 0;
    }

    public override string ToString()
    {
        var descStr =  Descriptor.ToString();
        var lines = descStr.Split('\n').ToList();
        lines.Insert(1, $"  Offset: 0x{Offset:X8}");
        descStr = string.Join('\n', lines);

        return descStr;
    }

    public void Dispose()
    {
        if (Disposed)
            return;
        
        Data.Dispose();
        Disposed = true;
    }

    public async ValueTask DisposeAsync()
    {
        if (Disposed)
            return;
        
        await Data.DisposeAsync();
        Disposed = true;
    }
}