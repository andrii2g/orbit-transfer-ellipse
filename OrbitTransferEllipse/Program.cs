namespace OrbitTransferEllipse;

internal static class Program
{
    public static int Main(string[] args)
    {
        if (args is ["--help" or "-h"])
        {
            Console.WriteLine(CommandLineOptions.Usage);
            return 0;
        }

        if (!CommandLineOptions.TryParse(args, out CommandLineOptions? options, out string error))
        {
            Console.Error.WriteLine(error);
            Console.Error.WriteLine(CommandLineOptions.Usage);
            return 2;
        }

        HohmannTransfer transfer;
        try
        {
            transfer = HohmannTransfer.Calculate(
                options.DepartureRadius, options.ArrivalRadius, options.GravitationalParameter);
        }
        catch (ArgumentException exception)
        {
            Console.Error.WriteLine(exception.Message);
            return 2;
        }

        try
        {
            WriteSvg(options.OutputPath, transfer);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
            or ArgumentException or NotSupportedException)
        {
            Console.Error.WriteLine($"Could not write '{options.OutputPath}': {exception.Message}");
            return 1;
        }

        Console.WriteLine($"Wrote {options.OutputPath}");
        return 0;
    }

    private static void WriteSvg(string path, HohmannTransfer transfer)
    {
        string destination = Path.GetFullPath(path);
        string? directory = Path.GetDirectoryName(destination);
        if (directory is null || Path.EndsInDirectorySeparator(destination))
        {
            throw new ArgumentException("Specify a filename for the SVG output.");
        }

        // Stage the SVG beside its destination so an incomplete write cannot replace an existing diagram.
        string temporaryFile = Path.Combine(directory, $".{Path.GetRandomFileName()}.tmp");
        bool removeTemporaryFile = false;
        try
        {
            using (var output = new FileStream(temporaryFile, FileMode.CreateNew, FileAccess.Write))
            {
                removeTemporaryFile = true;
                SvgDiagram.Write(output, transfer);
            }

            File.Move(temporaryFile, destination, overwrite: true);
            removeTemporaryFile = false;
        }
        finally
        {
            if (removeTemporaryFile)
            {
                File.Delete(temporaryFile);
            }
        }
    }
}
