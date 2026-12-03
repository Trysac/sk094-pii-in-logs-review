using Xunit;

namespace Trysac.PiiInLogsReview.Tests;

/// <summary>Rule level tests of the scanner (inert samples, never executed).</summary>
public sealed class ScannerTests
{
    private static void Expect(string source, params string[] rules)
    {
        Assert.Equal(rules, Scanner.ScanSource("a.cs", source).Select(f => f.Rule).ToArray());
    }

    [Fact]
    public void R01Positive()
    {
        Expect("_logger.LogInformation(\"{Email}\", email);", "SK094-R01");
        Expect("_logger.LogInformation(\"{UserEmail}\", u.UserEmail);", "SK094-R01");
        Expect("_logger.LogWarning(\"{Token}\", token);", "SK094-R01");
    }

    [Fact]
    public void R01Negative()
    {
        Expect("_logger.LogInformation(\"Processed {OpaqueId}\", opaqueId);");
        Expect("_logger.LogInformation(\"{ClassName}\", className);");
        Expect("_logger.LogInformation(\"Mailbox {Id}\", id);");
        Expect("_logger.LogInformation(\"waiting\", cancellationToken);");
        Expect("_logger.LogInformation(\"{Email}\", Mask(email));");
        Expect("Console.WriteLine(email);");
        Expect("var x = catalog.Email;");
        Expect("// _logger.LogInformation(\"{Email}\", email);");
    }

    [Fact]
    public void R02Positive()
    {
        Expect("_logger.LogInformation(\"User {@user}\", user);", "SK094-R02");
        Expect("Log.Information(\"User {$user}\", user);", "SK094-R02");
        Expect("_logger.LogInformation(\"u \" + user.ToString());", "SK094-R02");
        Expect("_logger.LogInformation(JsonSerializer.Serialize(order));", "SK094-R02");
    }

    [Fact]
    public void R02Negative()
    {
        Expect("_logger.LogInformation(\"User {UserId}\", userId);");
        Expect("_logger.LogInformation(\"id \" + userId.ToString());");
    }

    [Fact]
    public void R03Positive()
    {
        Expect("_logger.LogInformation(\"Auth {Header}\", request.Headers[\"Authorization\"]);", "SK094-R03");
        Expect("_logger.LogInformation(\"{Headers}\", request.Headers);", "SK094-R03");
        Expect("_logger.LogInformation(\"c {Cookie}\", cookie);", "SK094-R03");
        Expect("_logger.LogInformation(\"c {V}\", r.Headers[\"Set-Cookie\"]);", "SK094-R03");
    }

    [Fact]
    public void R03Negative()
    {
        Expect("_logger.LogInformation(\"Agent {Agent}\", request.Headers[\"User-Agent\"]);");
    }

    [Fact]
    public void R04Positive()
    {
        Expect("_logger.LogInformation(\"Body {Body}\", body);", "SK094-R04");
        Expect("_logger.LogInformation(reader.ReadToEnd());", "SK094-R04");
        Expect("_logger.LogInformation(\"{P}\", requestPayload);", "SK094-R04");
    }

    [Fact]
    public void R04Negative()
    {
        Expect("_logger.LogInformation(\"Done {Count}\", count);");
        Expect("_logger.LogInformation(\"Body {Body}\", Sanitize(body));");
    }

    [Fact]
    public void R05Positive()
    {
        Expect("_logger.LogError(ex, \"Failed {Request}\", request);", "SK094-R05");
        Expect("_logger.LogError(ex.Data.Count.ToString());", "SK094-R05");
    }

    [Fact]
    public void R05Negative()
    {
        Expect("_logger.LogError(ex, \"Failed {OrderId}\", orderId);");
        Expect("_logger.LogError(ex, \"Failed {RequestId}\", requestId);");
    }

    [Fact]
    public void R06Positive()
    {
        Expect("_logger.LogDebug(\"Phone {Phone}\", phone);", "SK094-R01", "SK094-R06");
        Expect("_logger.Log(LogLevel.Debug, \"{Phone}\", phone);", "SK094-R01", "SK094-R06");
    }

    [Fact]
    public void R06Negative()
    {
        Expect("_logger.LogDebug(\"Count {Count}\", count);");
        Expect("if (env.IsDevelopment())\n{\n    _logger.LogDebug(\"{Phone}\", phone);\n}", "SK094-R01");
        Expect("_logger.LogInformation(\"{Phone}\", phone);", "SK094-R01");
    }

    [Fact]
    public void MultiLineAndCrLfStatements()
    {
        Expect("_logger.LogInformation(\r\n    \"x {Email}\",\r\n    email);\r\n", "SK094-R01");
        var found = Scanner.ScanSource("m.cs", "var a = 1;\n_logger.LogInformation(\n  \"x {Email}\",\n  email);");
        Assert.Equal(2, found.Single().Line);
        Assert.Equal("m.cs", found.Single().File);
    }

    [Fact]
    public void DescribeAndRuleIds()
    {
        Assert.Equal(6, Scanner.RuleIds.Count);
        foreach (var id in Scanner.RuleIds)
        {
            Assert.NotEmpty(Scanner.Describe(id));
        }
        var error = Assert.Throws<PiiReviewException>(() => Scanner.Describe("SK094-R99"));
        Assert.Equal("unknown_rule", error.Code);
    }

    [Fact]
    public void LimitsAndNulls()
    {
        var big = new string('a', Scanner.MaxFileBytes + 1);
        Assert.Equal("source_too_large", Assert.Throws<PiiReviewException>(() => Scanner.ScanSource("a.cs", big)).Code);
        Assert.Throws<ArgumentNullException>(() => Scanner.ScanSource(null!, "x"));
        Assert.Throws<ArgumentNullException>(() => Scanner.ScanSource("a.cs", null!));
        Assert.Throws<ArgumentNullException>(() => Scanner.ScanPath(null!));
        Assert.Throws<ArgumentNullException>(() => Scanner.Describe(null!));
    }

    [Fact]
    public void FindingsAreSortedByLineThenRule()
    {
        var found = Scanner.ScanSource("a.cs", "_logger.LogInformation(\"{Body}\", body);\n_logger.LogInformation(\"{Email}\", email);");
        Assert.Equal([1, 2], found.Select(f => f.Line).ToArray());
    }

    [Fact]
    public void ExceptionConstructors()
    {
        var cause = new InvalidOperationException("cause");
        Assert.Equal("error", new PiiReviewException().Code);
        Assert.Equal("m", new PiiReviewException("m").Message);
        Assert.Equal("error", new PiiReviewException("m").Code);
        Assert.Same(cause, new PiiReviewException("m", cause).InnerException);
        Assert.Equal("error", new PiiReviewException("m", cause).Code);
        Assert.Equal("c", new PiiReviewException("c", "m").Code);
    }
}
