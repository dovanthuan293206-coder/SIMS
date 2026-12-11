using System.Globalization;

namespace SIMS.Common
{
    /// <summary>One validation / business error. Field is empty for a general (form-level) error.</summary>
    public sealed record ValidationError(string Field, string Message);

    public sealed class Result
    {
        private Result(bool succeeded, IReadOnlyList<ValidationError> errors) { Succeeded = succeeded; Errors = errors; }
        public bool Succeeded { get; }
        public IReadOnlyList<ValidationError> Errors { get; }
        public string FirstMessage => Errors.Count > 0 ? string.Join(" ", Errors.Select(e => e.Message)) : string.Empty;

        public static Result Ok() => new(true, Array.Empty<ValidationError>());
        public static Result Fail(string message) => new(false, new[] { new ValidationError(string.Empty, message) });
        public static Result Fail(string field, string message) => new(false, new[] { new ValidationError(field, message) });
        public static Result Fail(IEnumerable<ValidationError> errors) => new(false, errors.ToList());
    }

    public sealed class Result<T>
    {
        private Result(bool succeeded, T? value, IReadOnlyList<ValidationError> errors) { Succeeded = succeeded; Value = value; Errors = errors; }
        public bool Succeeded { get; }
        public T? Value { get; }
        public IReadOnlyList<ValidationError> Errors { get; }
        public string FirstMessage => Errors.Count > 0 ? string.Join(" ", Errors.Select(e => e.Message)) : string.Empty;

        public static Result<T> Ok(T value) => new(true, value, Array.Empty<ValidationError>());
        public static Result<T> Fail(string message) => new(false, default, new[] { new ValidationError(string.Empty, message) });
        public static Result<T> Fail(string field, string message) => new(false, default, new[] { new ValidationError(field, message) });
        public static Result<T> Fail(IEnumerable<ValidationError> errors) => new(false, default, errors.ToList());
    }

    public sealed class PagedResult<T>
    {
        public PagedResult(IReadOnlyList<T> items, int page, int pageSize, int totalCount)
        {
            Items = items; Page = page; PageSize = pageSize; TotalCount = totalCount;
        }
        public IReadOnlyList<T> Items { get; }
        public int Page { get; }
        public int PageSize { get; }
        public int TotalCount { get; }
        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
        public bool HasPrevious => Page > 1;
        public bool HasNext => Page < TotalPages;
    }

    public static class Paging
    {
        public const int MaxPageSize = 100;
        public static (int Page, int PageSize) Normalize(int page, int pageSize) =>
            (Math.Max(1, page), Math.Clamp(pageSize, 1, MaxPageSize));
    }

    /// <summary>Builds sequential ids such as SV00001 or C001.</summary>
    public static class IdGenerator
    {
        public static string NextAfter(string prefix, int width, IEnumerable<string> existingIds)
        {
            var max = 0;
            foreach (var id in existingIds)
            {
                if (id.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                    int.TryParse(id.AsSpan(prefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out var n) && n > max)
                {
                    max = n;
                }
            }
            return prefix + (max + 1).ToString("D" + width, CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Thrown by a repository when a unique value (id, e-mail, course code...) already exists.</summary>
    public sealed class DuplicateEntityException : Exception
    {
        public DuplicateEntityException(string message) : base(message) { }
    }

    public static class AcademicPrograms
    {
        // starts with the built-in majors; ProgramService.RefreshAsync replaces it with the list stored in the database
        private static volatile IReadOnlyList<string> _all = new[] { "Computing", "Business", "Graphic Design", "Hospitality Management" };
        public static IReadOnlyList<string> All => _all;
        public static void Load(IEnumerable<string> names)
        {
            var list = names.Where(n => !string.IsNullOrWhiteSpace(n))
                .Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(n => n, StringComparer.OrdinalIgnoreCase).ToArray();
            if (list.Length > 0) _all = list;   // never leave the system without a program
        }
        public static bool IsValid(string? program) => program is not null && All.Contains(program, StringComparer.OrdinalIgnoreCase);
    }

    public static class RoleNames
    {
        public const string Admin = "Admin";
        public const string Faculty = "Faculty";
        public const string Student = "Student";
        public const string AdminOrFaculty = Admin + "," + Faculty;
    }

    public static class ClaimNames
    {
        public const string StudentId = "StudentId";
        public const string FullName = "FullName";
    }
}
