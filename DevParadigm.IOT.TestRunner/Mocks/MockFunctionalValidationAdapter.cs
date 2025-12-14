using DevParadigm.Common.Enum;
using DevParadigm.Common.Results;
using DevParadigm.Interface;
using DevParadigm.Basement.Units;
using System;
using System.Threading.Tasks;

namespace DevParadigm.IOT.TestRunner.Mocks
{
    public class MockFunctionalValidationAdapter<TInput, TContext> : IFunctionalValidationAdapter<TInput, TContext>
    {
        public string RuleId => "MockRule";
        public ValidationLevel Level => ValidationLevel.Mandatory;
        public string FailureMessage => "Mock Failure";
        public string NonMandatoryTip => "";
        public TContext FunctionalContext => default!;
        public Func<TInput, TContext, ValidationResult<TInput>> ValidatorFunc => (i, c) => ValidationResult<TInput>.Success(i);

        public Task<ApiResult<bool>> ValidateAsync(TInput input, BusinessUnit context)
        {
            return Task.FromResult(ApiResult<bool>.Ok(true));
        }
    }
}
