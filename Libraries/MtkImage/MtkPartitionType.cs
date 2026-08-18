namespace MtkImage;

public sealed class MtkPartitionType
{
    public MtkPartitionDataType DataType { get; set; }
    public int Reserved0 { get; set; }
    public int Reserved1 { get; set; }
    public MtkPartitionTypeGroup TypeGroup { get; set; }

    public int Encoded =>
        ((int)TypeGroup << 24)
        | ((int)Reserved1 << 16)
        | ((int)Reserved0 << 8)
        | ((int)DataType);

    public MtkPartitionType()
    {
    }
    
    public MtkPartitionType(int encodedData)
    {
        DataType = (MtkPartitionDataType)(encodedData & 0xFF);
        Reserved0 = (encodedData >> 8) & 0xFF;
        Reserved1 = (encodedData >> 16) & 0xFF;
        TypeGroup = (MtkPartitionTypeGroup)((encodedData >> 24) & 0xFF);
    }
}