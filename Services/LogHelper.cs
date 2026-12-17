using System.Text;

namespace PriceTracker.Services
{
    public static class LogHelper
    {
        private static readonly object _lock = new object();

        public static void Write(string filePath, string message)
        {
            lock (_lock)
            {
                try
                {
                    using (var fs = new FileStream(filePath, FileMode.Append, FileAccess.Write, FileShare.Read))
                    using (var writer = new StreamWriter(fs, Encoding.UTF8))
                    {
                        writer.WriteLine(message);
                        writer.Flush();
                    }
                }
                catch (IOException)
                {
                    
                }
            }
        }
    }
}