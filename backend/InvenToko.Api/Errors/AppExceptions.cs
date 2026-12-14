namespace InvenToko.Api.Errors;

// error "yang udah ketebak" dari aturan bisnis
// service tinggal throw, nanti GlobalExceptionHandler yang ngubah jadi response JSON
public abstract class AppException : Exception
{
    protected AppException(int statusCode, string title, string detail) : base(detail)
    {
        StatusCode = statusCode;
        Title = title;
    }

    public int StatusCode { get; }

    public string Title { get; }
}

// 404: data yang dicari ga ada
public class NotFoundException : AppException
{
    public NotFoundException(string resource, int id)
        : base(StatusCodes.Status404NotFound, $"{resource} tidak ditemukan.", $"{resource} dengan id {id} tidak ada di database.")
    {
    }
}

// 409: bentrok sama data yang udah ada, misal nama dobel
public class ConflictException : AppException
{
    public ConflictException(string title, string detail)
        : base(StatusCodes.Status409Conflict, title, detail)
    {
    }
}

// 401: login gagal
public class UnauthorizedException : AppException
{
    public UnauthorizedException(string detail)
        : base(StatusCodes.Status401Unauthorized, "Login gagal.", detail)
    {
    }
}

// 400: input lolos validasi attribute, tapi salah secara aturan bisnis (misal kategori ga ada)
public class BusinessValidationException : AppException
{
    public BusinessValidationException(string field, string message)
        : base(StatusCodes.Status400BadRequest, "Data yang dikirim tidak valid.", message)
    {
        Errors = new Dictionary<string, string[]> { [field] = [message] };
    }

    public IDictionary<string, string[]> Errors { get; }
}
