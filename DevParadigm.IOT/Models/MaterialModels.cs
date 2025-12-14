using System;

namespace DevParadigm.IOT.Models
{
    public class LoadingInput
    {
        public string DeviceId { get; set; } = "PLC01"; // Default or required
        public required string MaterialId { get; set; }
        public int Quantity { get; set; }
    }

    public class LoadingTask
    {
        public Guid Id { get; set; }
        public required string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class LoadingResult
    {
        public bool Success { get; set; }
        public required string Message { get; set; }
        public DateTime CompletedAt { get; set; }
    }
}
