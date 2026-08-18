namespace MtkImage;

using System.Text;

public class MtkPartitionDescriptor
{
    public const int Magic = 0x58881688;
    public const int ExtendedMagic = 0x58891689;
    public const int MaxSize = 512;
    public const int MaxNameSize = 32;
    public const int DefaultAlignment = 16;
    
    private readonly byte[] _nameBytes = new byte[32];
    
    public string Name
    {
        get => Encoding.ASCII.GetString(_nameBytes).TrimEnd('\0');
        set
        {
            Array.Clear(_nameBytes, 0, _nameBytes.Length);
            
            var bytes = Encoding.ASCII.GetBytes(value);
            for (var i = 0; i < MaxNameSize && i < bytes.Length; i++)
            {
                _nameBytes[i] = bytes[i];
            }
        }
    }
    
    public uint DataSizeLow { get; set; }
    public uint LoadAddressLow { get; set; }
    public uint LoadOrigin { get; set; } = 0xFFFFFFFF;

    public bool IsExtended { get; set; } = true;

    public uint HeaderSize { get; set; } = MaxSize;
    public uint HeaderVersion { get; set; } = 1;

    public MtkPartitionType Type { get; set; } = new()
    {
        DataType = MtkPartitionDataType.Raw,
        TypeGroup = MtkPartitionTypeGroup.AP
    };
    
    public bool IsLastPartition { get; set; } = true;

    public uint Alignment { get; set; } = DefaultAlignment;
    public uint DataSizeHigh { get; set; } = 0x12345678;
    public uint LoadAddressHigh { get; set; } = 0x12345678;
    // public bool IsScrambled { get; set; }
    
    public ulong ExtendedDataSize => ((ulong)DataSizeHigh << 32) | DataSizeLow;
    public ulong ExtendedLoadAddress => ((ulong)LoadAddressHigh << 32) | LoadAddressLow;

    public MtkPartitionDescriptor()
    {
    }
    
    public MtkPartitionDescriptor(Stream stream)
    {
        using var reader = new BinaryReader(stream, Encoding.UTF8, true);
        
        var startOffest = stream.Position;
        var basicMagic = reader.ReadUInt32();
        if (basicMagic != Magic)
        {
            throw new InvalidOperationException("Not a Mediatek partition descriptor.");
        }
        
        DataSizeLow = reader.ReadUInt32();
        
        _nameBytes = reader.ReadBytes(MaxNameSize);

        LoadAddressLow = reader.ReadUInt32();
        LoadOrigin = reader.ReadUInt32();

        var extendedMagic = reader.ReadUInt32();
        if (extendedMagic == ExtendedMagic)
        {
            IsExtended = true;
            HeaderSize = reader.ReadUInt32();
            HeaderVersion = reader.ReadUInt32();
            Type = new(reader.ReadInt32());
            IsLastPartition = reader.ReadUInt32() == 1;
            Alignment = reader.ReadUInt32();
            DataSizeHigh = reader.ReadUInt32();
            LoadAddressHigh = reader.ReadUInt32();
            // IsScrambled = reader.ReadUInt32() == 1;
        }
        
        var headerByteCount = stream.Position -  startOffest;
        stream.Position += MaxSize - headerByteCount;
    }

    public void Write(Stream stream)
    {
        using var writer = new BinaryWriter(stream, Encoding.UTF8, true);
        
        var startOffest = stream.Position;
        
        writer.Write(Magic);
        writer.Write(DataSizeLow);
        writer.Write(_nameBytes);
        writer.Write(LoadAddressLow);
        writer.Write(LoadOrigin);

        if (IsExtended)
        {
            writer.Write(ExtendedMagic);
            writer.Write(HeaderSize);
            writer.Write(HeaderVersion);
            writer.Write(Type.Encoded);
            writer.Write(IsLastPartition ? 1 : 0);
            writer.Write(Alignment);
            writer.Write(DataSizeHigh);
            writer.Write(LoadAddressHigh);
            // writer.Write(IsScrambled ? 1 : 0);
        }
        
        var writtenDataSize =  writer.BaseStream.Position - startOffest;
        var fillerBytes = new byte[MaxSize - writtenDataSize];
        Array.Fill<byte>(fillerBytes, 0xFF);
        writer.Write(fillerBytes);
    }

    public override string ToString()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"'{Name}':");
        sb.AppendLine($"  32-bit data size: {DataSizeLow} bytes");

        var loadAddressString = $"0x{LoadAddressLow:X8}";
        if (LoadAddressLow == 0xFFFFFFFF)
        {
            loadAddressString = $"externally determined (0x{LoadAddressLow:X8})";
        }
        else if (LoadAddressLow == 0x12345678)
        {
            loadAddressString = $"don't care (0x{LoadAddressLow:X8})";
        }
        
        sb.AppendLine($"  32-bit load address: {loadAddressString}");
        sb.AppendLine($"  Load origin: {(LoadOrigin == 0xFFFFFFFF ? "bottom of memory" : "top of memory")}");

        if (IsExtended)
        {
            sb.AppendLine("  Extended information:");
            sb.AppendLine($"    Header size: {HeaderSize} bytes");
            sb.AppendLine($"    Header version: {HeaderVersion}");
            sb.AppendLine($"    Image type: {Type}");
            sb.AppendLine($"    Is last image in file: {(IsLastPartition ? "YES" : "NO")}");
            sb.AppendLine($"    Alignment: {Alignment} bytes");
            // sb.AppendLine($"    Is scrambled: {IsScrambled}");
            sb.AppendLine($"    64-bit data size: {ExtendedDataSize} bytes");
            sb.AppendLine($"    64-bit load address: 0x{ExtendedLoadAddress:X16}");
        }
        
        return sb.ToString();
    }
}