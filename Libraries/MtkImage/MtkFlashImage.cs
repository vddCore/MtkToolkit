namespace MtkImage;

public sealed class MtkFlashImage : IDisposable, IAsyncDisposable
{
    private readonly Stream? _stream = null;
    private readonly List<MtkPartition> _partitions = [];

    public IReadOnlyList<MtkPartition> Partitions => _partitions;

    public MtkFlashImage(IEnumerable<MtkPartition> partitions)
    {
        _partitions.AddRange(partitions);
    }
    
    public MtkFlashImage(string fileName)
        : this(new FileStream(fileName, FileMode.Open, FileAccess.Read, FileShare.Read))
    {
    }

    public MtkFlashImage(Stream stream)
    {
        _stream = stream;

        MtkPartition partition;
        do
        {
            partition = new MtkPartition(_stream);

            _partitions.Add(partition);

            while (stream.Position % partition.Descriptor.Alignment != 0)
                stream.Position++;
        } while (!partition.Descriptor.IsLastPartition);
    }

    public List<MtkPartition> FindPartitionsByName(string name)
        => [.. _partitions.Where(p => p.Descriptor.Name == name)];

    public void Write(Stream stream)
    {
        foreach (var partition in _partitions)
            partition.Write(stream, align: true);
    }

    public void Dispose()
    {
        _stream?.Dispose();

        foreach (var partition in _partitions)
        {
            if (!partition.Disposed)
                partition.Dispose();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_stream != null)
        {
            await _stream.DisposeAsync();
        }

        foreach (var partition in _partitions)
        {
            if (!partition.Disposed) 
                await partition.DisposeAsync();
        }
    }
}