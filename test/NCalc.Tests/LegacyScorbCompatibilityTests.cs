using NCalc.Exceptions;
using NCalc.Helpers;

namespace NCalc.Tests;

public class LegacyScorbCompatibilityTests
{
    private const ExpressionOptions Legacy = ExpressionOptions.PreserveLegacyScorbBehavior;

    [Test]
    [Arguments("'05' = 5", false, true)]
    [Arguments("true = 'true'", false, true)]
    [Arguments("2.0 in (1, 2, 3)", false, true)]
    [Arguments("in('05', 5, 6)", false, true)]
    [Arguments("'2' in (1, 2, 3)", true, true)]
    public async Task ShouldPreserveLegacyComparisonAndMembership(string formula, bool legacy, bool current)
    {
        await Assert.That(new Expression(formula, Legacy).Evaluate<bool>()).IsEqualTo(legacy);
        await Assert.That(new Expression(formula).Evaluate<bool>()).IsEqualTo(current);
    }

    [Test]
    public async Task ShouldUseTheLegacyComparisonForNonConvertibleDomainValues()
    {
        var legacy = new Expression("[domain] > 'a'", Legacy);
        var current = new Expression("[domain] > 'a'");
        legacy.Parameters["domain"] = current.Parameters["domain"] = new object();

        var error = Assert.Throws<NCalcEvaluationException>(() => legacy.Evaluate());
        await Assert.That(error.InnerException).IsTypeOf<InvalidCastException>();
        await Assert.That(current.Evaluate()).IsTypeOf<bool>();
    }

    [Test]
    public async Task ShouldRejectNewSyntaxAndBuiltInsOnlyInLegacyMode()
    {
        const string formula = "'left' ?? 'right'";
        await Assert.That(new Expression(formula).Evaluate<string>()).IsEqualTo("left");
        Assert.Throws<NCalcParserException>(() => new Expression(formula, Legacy).Evaluate());

        await Assert.That(new Expression("isNullOrEmpty('')").Evaluate<bool>()).IsTrue();
        Assert.Throws<NCalcFunctionNotFoundException>(() => new Expression("isNullOrEmpty('')", Legacy).Evaluate());
        await Assert.That(BuiltInFunctionHelper.GetBuiltInFunctionNames(preserveLegacyScorbBehavior: true))
            .DoesNotContain("isNullOrEmpty");
    }
}
