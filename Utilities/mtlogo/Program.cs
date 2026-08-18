namespace mtlogo;

using MtkImage;

internal class Program
{
    static void Main(string[] args)
    {
        using var stream = File.OpenRead("/code/oilsky-g88/bin/firmware/partitions/lk_a.bin");

        var mtkImage = new MtkFlashImage(stream);

        foreach (var partition in mtkImage.Partitions)
        {
            Console.WriteLine(partition.Descriptor);
        }
    }
}