using System;
using System.Collections.Generic;
using System.Text.Json;

namespace Epa.Camd.Logger
{
    public static class JsonConsole
    {
        public static void WriteFatal(string message, Exception exception)
        {
            Console.Error.WriteLine(JsonSerializer.Serialize(new Dictionary<string, object>
            {
                ["@t"] = DateTimeOffset.UtcNow,
                ["@l"] = "Fatal",
                ["@m"] = message,
                ["@x"] = exception.ToString()
            }));
        }
    }
}
