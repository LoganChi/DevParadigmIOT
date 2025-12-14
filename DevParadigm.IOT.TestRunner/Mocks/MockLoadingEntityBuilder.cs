using DevParadigm.Interface;
using DevParadigm.IOT.Models;
using DevParadigm.Basement.Units;
using System;

namespace DevParadigm.IOT.TestRunner.Mocks
{
    public class MockLoadingEntityBuilder : IEntityBuilder<LoadingInput, LoadingTask>
    {
        public LoadingTask Build(LoadingInput input, BusinessUnit unit)
        {
            return new LoadingTask
            {
                Id = Guid.NewGuid(),
                Status = "Created",
                CreatedAt = DateTime.Now
            };
        }
    }
}