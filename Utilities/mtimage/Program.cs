using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Mono.Options;
using MtkImage;
using mtimage;

var _operationMode = OperationMode.Help;
var _operationModeSwitches = 0;
var _outPath = string.Empty;
var _saveHeaders = false;
var _paths = new List<string>();

var _optionSet = new OptionSet
{
    {
        "i|inspect", "inspect specified partition(s).", _ =>
        {
            _operationMode = OperationMode.Inspect;
            _operationModeSwitches++;
        }
    },

    {
        "v|validate", "validate the provided image(s).", _ =>
        {
            _operationMode = OperationMode.Validate;
            _operationModeSwitches++;
        }
    },
    
    {
        "x|extract", "extract specified partition(s).", _ =>
        {
            _operationMode = OperationMode.Extract;
            _operationModeSwitches++;
        }
    },
    { "H|save-header", "save partition header alongside data", _ => _saveHeaders = true},

    {
        "o|out=", "when packing -- output file path.\n\b\bwhen extracting -- output directory path.", (path) =>
        {
            _outPath = path;
        }
    }
};

try
{
    _paths.AddRange(
        _optionSet.Parse(args)
    );

    if (_operationModeSwitches != 1)
    {
        throw new Exception("exactly one operation mode is required.");
    }
    
    if (_paths.Count == 0)
    {
        Terminate("no input files provided.");   
    }
    
    switch (_operationMode)
    {
        case OperationMode.Help:
            Help (); return;
        
        case OperationMode.Inspect:
            Inspect(); return;
        
        case OperationMode.Validate:
            Validate(); return;
        
        case OperationMode.Extract:
            Extract(); return;
        
    }
}
catch (Exception e)
{
    Help(e.Message);
}

void Help(string errorMessage = "")
{
    var ver = Assembly.GetExecutingAssembly().GetName().Version!;
    Console.WriteLine($"mtimage v{ver.Major}.{ver.Minor}");
    Console.WriteLine("mediatek flash image manipulation tool.");
    Console.WriteLine("---");
    
    if (!string.IsNullOrEmpty(errorMessage)) 
        Console.WriteLine(errorMessage);
    
    _optionSet.WriteOptionDescriptions(Console.Out);
}

void Inspect()
{
    foreach (var path in _paths)
    {
        if (!File.Exists(path))
            Terminate($"file '{path}' does not exist.");
    }

    for (var i = 0; i < _paths.Count; i++)
    {
        var file = _paths[i];

        try
        {
            using (var flashImage = new MtkFlashImage(file))
            {
                Console.WriteLine($"[i] inspecting {file}");
                for (var j = 0; j < flashImage.Partitions.Count; j++)
                {
                    Console.Write(flashImage.Partitions[j]);

                    if (j < flashImage.Partitions.Count - 1)
                        Console.WriteLine();
                }
            }

            if (i < _paths.Count - 1)
            {
                Console.WriteLine();
            }
        }
        catch
        {
            Console.WriteLine($"[!] {file} appears to be corrupt.");
        }
    }
}

void Validate()
{
    foreach (var path in _paths)
    {
        if (!File.Exists(path))
            Terminate($"file '{path}' does not exist.");
    }
    
    var valid = 0;
    var invalid = 0;
    
    for (var i = 0; i < _paths.Count; i++)
    {
        var file = _paths[i];
        
        try
        {
            using (new MtkFlashImage(file))
            {
                Console.WriteLine($"[✓] {file}");
                valid++;
            }
        }
        catch
        {
            Console.WriteLine($"[!] {file}");
            invalid++;
        }

    }
    
    Console.WriteLine($"{valid} validated successfully, {invalid} failed validation.");
}

void Extract()
{
    if (string.IsNullOrEmpty(_outPath))
    {
        Console.WriteLine("[*] no output path provided, assuming current directory.");
        _outPath = Environment.CurrentDirectory;
    }
    
    Directory.CreateDirectory(_outPath);
    
    foreach (var file in _paths)
    {
        if (!File.Exists(file))
            Terminate($"file '{file}' does not exist.");
    }

    foreach (var path in _paths)
    {
        try
        {
            using (var flashImage = new MtkFlashImage(path))
            {
                Console.WriteLine($"[i] extracting {path}...");
                
                var outDir = Path.Combine(
                    _outPath,
                    Path.GetFileNameWithoutExtension(path)
                );

                Directory.CreateDirectory(outDir);
                foreach (var partition in flashImage.Partitions)
                {
                    var baseFilePath = Path.Combine(
                        outDir,
                        partition.Descriptor.Name
                    );

                    var dataFilePath = $"{baseFilePath}_{partition.Offset:X8}.dat";
                    var headerFilePath = $"{baseFilePath}_{partition.Offset:X8}.phd";

                    try
                    {
                        if (_saveHeaders)
                        {
                            using (var fs = new FileStream(headerFilePath, FileMode.Create))
                            {
                                partition.Descriptor.Write(fs);
                                Console.WriteLine($"[✓] {headerFilePath}");
                            }
                        }
                    }
                    catch
                    {
                        Console.WriteLine($"[!] could not write a partition header to {headerFilePath}.");
                    }

                    try
                    {
                        using (var fs = new FileStream(dataFilePath, FileMode.Create))
                        {
                            partition.Write(fs, false, true);
                            Console.WriteLine($"[✓] {dataFilePath}");
                        }
                    }
                    catch
                    {
                        Console.WriteLine($"[!] could not write a partition data to {dataFilePath}.");
                    }
                }
            }
        }
        catch
        {
            Console.WriteLine($"[!] {path} appears to be corrupt.");
        }
    }
}

[DoesNotReturn]
void Terminate(string why, int exitCode = 1)
{
    Console.WriteLine($"[!] {why}");
    Environment.Exit(exitCode);
}