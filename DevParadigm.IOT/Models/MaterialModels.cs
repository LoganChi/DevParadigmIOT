using System;

namespace DevParadigm.IOT.Models
{
    public class LoadingInput
    {
        public string MaterialId { get; set; }
        public int Quantity { get; set; }
    }

    public class LoadingTask
    {
        public Guid Id { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class LoadingResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public DateTime CompletedAt { get; set; }
    }
}
