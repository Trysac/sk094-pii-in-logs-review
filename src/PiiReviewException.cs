namespace Trysac.PiiInLogsReview;

/// <summary>Base error of this library. <see cref="Code"/> is a stable machine-readable identifier.</summary>
public sealed class PiiReviewException : Exception
{
    /// <summary>Creates an error with the generic code <c>error</c>.</summary>
    public PiiReviewException()
        : this("error", "pii review error")
    {
    }

    /// <summary>Creates an error with the generic code <c>error</c> and a message.</summary>
    /// <param name="message">The message.</param>
    public PiiReviewException(string message)
        : this("error", message)
    {
    }

    /// <summary>Creates an error with the generic code <c>error</c>, a message and a cause.</summary>
    /// <param name="message">The message.</param>
    /// <param name="innerException">The cause.</param>
    public PiiReviewException(string message, Exception innerException)
        : base(message, innerException)
    {
        Code = "error";
    }

    /// <summary>Creates an error with a stable code and a message.</summary>
    /// <param name="code">The stable machine-readable code.</param>
    /// <param name="message">The message; it never carries scanned content.</param>
    public PiiReviewException(string code, string message)
        : base(message)
    {
        Code = code;
    }

    /// <summary>Gets the stable machine-readable code.</summary>
    public string Code { get; } = "error";
}
