#:package System.CommandLine@2.0.7

using System.CommandLine;
using System.CommandLine.Parsing;

Option<string> pathOption = new("--path")
{
    Description = "Path to the file to read (relative or absolute)."
};
pathOption.Validators.Add(result =>
{
    string? value = result.GetValueOrDefault<string>();

    if (string.IsNullOrWhiteSpace(value))
    {
        result.AddError("The --path option is required.");
        return;
    }

    if (!File.Exists(value))
    {
        result.AddError($"The file specified by --path does not exist: {value}");
    }
});

Option<int> offsetOption = new("--offset")
{
    Description = "Line number to start reading from (0-indexed).",
    DefaultValueFactory = _ => 0
};
offsetOption.Validators.Add(result =>
{
    int value = result.GetValueOrDefault<int>();

    if (value < 0)
    {
        result.AddError("The --offset value must be 0 or greater.");
    }
});

Option<int> limitOption = new("--limit")
{
    Description = "Maximum number of lines to read.",
    DefaultValueFactory = _ => 2000
};
limitOption.Validators.Add(result =>
{
    int value = result.GetValueOrDefault<int>();

    if (value < 1)
    {
        result.AddError("The --limit value must be 1 or greater.");
    }
});

RootCommand rootCommand = [
    pathOption,
    offsetOption,
    limitOption
];

ParseResult parseResult = rootCommand.Parse(args);

if (parseResult.Errors.Count > 0)
{
    foreach (ParseError error in parseResult.Errors)
    {
        Console.Error.WriteLine(error.Message);
    }

    return 1;
}

if (parseResult.GetValue(pathOption) is not string path)
{
    Console.Error.WriteLine("The --path value must be a valid string.");
    return 1;
}

int offset = parseResult.GetValue(offsetOption);
int limit = parseResult.GetValue(limitOption);

try
{
    int currentLine = 0;
    int linesPrinted = 0;

    foreach (string line in File.ReadLines(path))
    {
        if (currentLine++ < offset)
        {
            continue;
        }

        if (linesPrinted++ >= limit)
        {
            break;
        }

        Console.WriteLine(line);
    }

    return 0;
}
catch (Exception e)
{
    Console.Error.WriteLine($"An error occurred while reading the file: {e.Message}");
    return 1;
}