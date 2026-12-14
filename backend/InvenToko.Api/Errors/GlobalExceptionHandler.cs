using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace InvenToko.Api.Errors;

// semua exception yang lolos dari controller/service ditangkap di sini
// hasilnya selalu JSON ProblemDetails yang bentuknya sama, dan stack trace ga pernah dikirim ke client
public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService;
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(IProblemDetailsService problemDetailsService, ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var request = httpContext.Request;
        ProblemDetails problem;

        switch (exception)
        {
            case BusinessValidationException ex:
                _logger.LogWarning("Validasi bisnis gagal di {Method} {Path}: {Detail}", request.Method, request.Path, ex.Message);
                problem = new ValidationProblemDetails(ex.Errors) { Status = ex.StatusCode, Title = ex.Title };
                break;

            case AppException ex:
                // error yang udah ketebak (404, 409, 401) cukup warning, bukan error
                _logger.LogWarning("{Title} {Method} {Path}: {Detail}", ex.Title, request.Method, request.Path, ex.Message);
                problem = new ProblemDetails { Status = ex.StatusCode, Title = ex.Title, Detail = ex.Message };
                break;

            case DbUpdateException { InnerException: SqliteException { SqliteErrorCode: 19 } }:
                // 19 = constraint gagal (misal unique), bisa kejadian kalau 2 request barengan
                _logger.LogWarning("Constraint database gagal di {Method} {Path}", request.Method, request.Path);
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status409Conflict,
                    Title = "Data bentrok dengan data yang sudah ada.",
                    Detail = "Cek lagi data yang dikirim, kemungkinan ada nilai yang harus unik."
                };
                break;

            default:
                // error beneran: detailnya (termasuk stack trace) cuma masuk log server
                _logger.LogError(exception, "Error tak terduga di {Method} {Path}", request.Method, request.Path);
                problem = new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Terjadi kesalahan pada server.",
                    Detail = "Silakan coba lagi nanti. Kalau masih error, laporkan traceId di bawah ke admin."
                };
                break;
        }

        httpContext.Response.StatusCode = problem.Status!.Value;

        // exception sengaja ga dimasukin ke context, biar detailnya ga ikut ketulis ke response
        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem
        });
    }
}
