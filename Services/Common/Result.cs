// File: Services/Common/Result.cs
using System;
using System.Collections.Generic;

namespace Brasa.Services.Common;

/// <summary>
/// Categorizes failure modes returned by application services for clean HTTP/UI status mapping.
/// </summary>
public enum ErrorKind
{
    /// <summary>Operation succeeded.</summary>
    None = 0,

    /// <summary>Input failed validation or business rules.</summary>
    Validation = 1,

    /// <summary>Requested entity was not found.</summary>
    NotFound = 2,

    /// <summary>State conflict, duplicate record, or concurrency/rate-limit rejection.</summary>
    Conflict = 3,

    /// <summary>Operation is not permitted for the caller.</summary>
    Forbidden = 4,

    /// <summary>Unexpected internal failure.</summary>
    Unexpected = 5,

    /// <summary>Authentication credentials or token are missing, invalid, or expired.</summary>
    Unauthorized = 6,

    /// <summary>Account is temporarily locked out due to repeated failed attempts.</summary>
    Locked = 7
}

/// <summary>
/// Non-generic operation outcome wrapper with structured error classification and field validation details.
/// </summary>
public class Result
{
    /// <summary>
    /// Initializes a new <see cref="Result"/> instance.
    /// </summary>
    protected Result(
        bool isSuccess,
        ErrorKind errorKind,
        string? errorCode,
        string? errorMessage,
        IReadOnlyDictionary<string, string[]>? validationErrors = null)
    {
        IsSuccess = isSuccess;
        ErrorKind = errorKind;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
        ValidationErrors = validationErrors ?? new Dictionary<string, string[]>();
    }

    /// <summary>True when the operation completed without error.</summary>
    public bool IsSuccess { get; }

    /// <summary>True when the operation failed.</summary>
    public bool IsFailure => !IsSuccess;

    /// <summary>Failure category when <see cref="IsFailure"/> is true.</summary>
    public ErrorKind ErrorKind { get; }

    /// <summary>Machine-readable error identifier.</summary>
    public string? ErrorCode { get; }

    /// <summary>Human-readable localized error summary.</summary>
    public string? ErrorMessage { get; }

    /// <summary>Field-level validation errors keyed by property/field name.</summary>
    public IReadOnlyDictionary<string, string[]> ValidationErrors { get; }

    /// <summary>Creates a successful result.</summary>
    public static Result Success() => new(true, ErrorKind.None, null, null);

    /// <summary>Creates a failure result with the given error details.</summary>
    public static Result Failure(string message, ErrorKind kind = ErrorKind.Validation, string? code = null) =>
        new(false, kind, code, message);

    /// <summary>Creates a validation failure result from field errors.</summary>
    public static Result ValidationFailure(
        IReadOnlyDictionary<string, string[]> errors,
        string message = "Validation failed.") =>
        new(false, ErrorKind.Validation, "VALIDATION_ERROR", message, errors);

    /// <summary>Creates a not-found failure result.</summary>
    public static Result NotFound(string message, string code = "NOT_FOUND") =>
        new(false, ErrorKind.NotFound, code, message);

    /// <summary>Creates a conflict failure result.</summary>
    public static Result Conflict(string message, string code = "CONFLICT") =>
        new(false, ErrorKind.Conflict, code, message);
}

/// <summary>
/// Generic operation outcome wrapper carrying a typed payload when successful.
/// </summary>
/// <typeparam name="T">Payload type on success.</typeparam>
public sealed class Result<T> : Result
{
    private Result(
        bool isSuccess,
        T? value,
        ErrorKind errorKind,
        string? errorCode,
        string? errorMessage,
        IReadOnlyDictionary<string, string[]>? validationErrors = null)
        : base(isSuccess, errorKind, errorCode, errorMessage, validationErrors)
    {
        Value = value;
    }

    /// <summary>Result payload when <see cref="Result.IsSuccess"/> is true.</summary>
    public T? Value { get; }

    /// <summary>Creates a successful typed result.</summary>
    public static Result<T> Success(T value)
    {
        ArgumentNullException.ThrowIfNull(value);
        return new Result<T>(true, value, ErrorKind.None, null, null);
    }

    /// <summary>Creates a typed failure result.</summary>
    public new static Result<T> Failure(string message, ErrorKind kind = ErrorKind.Validation, string? code = null) =>
        new(false, default, kind, code, message);

    /// <summary>Creates a typed validation failure result for a single field.</summary>
    public static Result<T> ValidationFailure(string field, string message, string code = "VALIDATION_ERROR") =>
        new(
            false,
            default,
            ErrorKind.Validation,
            code,
            message,
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                [field] = new[] { message }
            });

    /// <summary>Creates a typed validation failure result from a field-error map.</summary>
    public new static Result<T> ValidationFailure(
        IReadOnlyDictionary<string, string[]> errors,
        string message = "Validation failed.") =>
        new(false, default, ErrorKind.Validation, "VALIDATION_ERROR", message, errors);

    /// <summary>Creates a typed not-found failure result.</summary>
    public new static Result<T> NotFound(string message, string code = "NOT_FOUND") =>
        new(false, default, ErrorKind.NotFound, code, message);

    /// <summary>Creates a typed conflict failure result.</summary>
    public new static Result<T> Conflict(string message, string code = "CONFLICT") =>
        new(false, default, ErrorKind.Conflict, code, message);

    /// <summary>Creates a typed unauthorized failure result.</summary>
    public static Result<T> Unauthorized(string message, string code = "UNAUTHORIZED") =>
        new(false, default, ErrorKind.Unauthorized, code, message);

    /// <summary>Creates a typed locked-out failure result.</summary>
    public static Result<T> Locked(string message, string code = "ACCOUNT_LOCKED") =>
        new(false, default, ErrorKind.Locked, code, message);
}
