using System.ComponentModel.DataAnnotations;
using Silo.Application.Exceptions;

namespace Silo.Application.Api.Features;

public class CreatePrintFormatHandler(WmsApiContext context)
    : IRequestHandler<CreatePrintFormatCommand, CreatePrintFormatVm>
{
    public async Task<CreatePrintFormatVm> Handle(CreatePrintFormatCommand request, CancellationToken cancellationToken)
    {
        var code = string.IsNullOrWhiteSpace(request.PrintFormatCode) ? null : request.PrintFormatCode.Trim();

        // TeamYar (SetPrintFormat) finds a print format by this code, so a code must identify only one format.
        if (code is not null
            && await context.PrintFormats.AsNoTracking()
                            .AnyAsync(f => f.PrintFormatCode == code && f.Id != (request.Id ?? 0), cancellationToken))
        {
            throw new SiloValidationException(new List<ValidationResult>
            {
                new($"Print format code '{code}' is already used by another print format.")
            });
        }

        var printFormat = new PrintFormat
        {
            Name = request.Name,
            PageTitle = request.PageTitle,
            Path = request.Path,
            ActionTypeId = request.ActionTypeId,
            PrintFormatCode = code
        };


        if (request.Id.HasValue && request.Id > 0)
        {
            printFormat.Id = request.Id.Value;
            context.PrintFormats.Update(printFormat);
        }
        else
        {
            await context.PrintFormats.AddAsync(printFormat, cancellationToken);
        }

        await context.SaveChangesAsync(cancellationToken);

        return new CreatePrintFormatVm
        {
            Result = printFormat.Id
        };
    }
}
