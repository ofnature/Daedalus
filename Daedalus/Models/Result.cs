using System;
using System.Diagnostics.CodeAnalysis;

namespace Daedalus.Models;

public readonly struct Result<T>
{
    private readonly T? _value;
    private readonly string? _error;

    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public T Value => IsSuccess ? _value! : throw new InvalidOperationException($"Cannot access Value on failed result: {_error}");

    public string Error => IsFailure ? _error! : throw new InvalidOperationException("Cannot access Error on successful result");

    private Result(T value)
    {
        _value = value;
        _error = null;
        IsSuccess = true;
    }

    private Result(string error)
    {
        _value = default;
        _error = error;
        IsSuccess = false;
    }

    public static Result<T> Success(T value) => new(value);

    public static Result<T> Failure(string error) => new(error);

    public bool TryGetValue([NotNullWhen(true)] out T? value)
    {
        value = _value;
        return IsSuccess;
    }

    public T GetValueOrDefault(T defaultValue = default!) => IsSuccess ? _value! : defaultValue;

    public Result<TNew> Map<TNew>(Func<T, TNew> mapper) =>
        IsSuccess ? Result<TNew>.Success(mapper(_value!)) : Result<TNew>.Failure(_error!);

    public Result<TNew> Bind<TNew>(Func<T, Result<TNew>> binder) =>
        IsSuccess ? binder(_value!) : Result<TNew>.Failure(_error!);

    public Result<T> OnSuccess(System.Action<T> action)
    {
        if (IsSuccess)
            action(_value!);
        return this;
    }

    public Result<T> OnFailure(System.Action<string> action)
    {
        if (IsFailure)
            action(_error!);
        return this;
    }

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<string, TResult> onFailure) =>
        IsSuccess ? onSuccess(_value!) : onFailure(_error!);

    public static implicit operator Result<T>(T value) => Success(value);

    public override string ToString() =>
        IsSuccess ? $"Success({_value})" : $"Failure({_error})";
}

public readonly struct Result
{
    private readonly string? _error;

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess { get; }

    public bool IsFailure => !IsSuccess;

    public string Error => IsFailure ? _error! : throw new InvalidOperationException("Cannot access Error on successful result");

    private Result(bool isSuccess, string? error = null)
    {
        IsSuccess = isSuccess;
        _error = error;
    }

    public static Result Success() => new(true);

    public static Result Failure(string error) => new(false, error);

    public Result OnSuccess(System.Action action)
    {
        if (IsSuccess)
            action();
        return this;
    }

    public Result OnFailure(System.Action<string> action)
    {
        if (IsFailure)
            action(_error!);
        return this;
    }

    public TResult Match<TResult>(Func<TResult> onSuccess, Func<string, TResult> onFailure) =>
        IsSuccess ? onSuccess() : onFailure(_error!);

    public override string ToString() =>
        IsSuccess ? "Success" : $"Failure({_error})";
}
