using Microsoft.Extensions.Logging;
using Silo.Application.Shared.Contracts;

namespace Silo.Application.Api.Features;

/// <summary>
/// Sets the print format of serials. The code is kept in Print.PrintType, which the label print data already exposes.
/// The code must match a print format (by name, or by id when it is a number).
/// </summary>
public class SetPrintFormatHandler(WmsApiContext context
    , ILogger<SetPrintFormatHandler> logger)
    : IRequestHandler<SetPrintFormatCommand, SetPrintFormatVm>, ITeamYarSecHandler
{
    public async Task<SetPrintFormatVm> Handle(SetPrintFormatCommand request, CancellationToken cancellationToken)
    {
        var serials = TeamYarHelper.NormalizeSerials(request.Serials);
        var formatCode = TeamYarHelper.Clean(request.PrintFormatCode);
        var errors = new List<string>();

        if (serials.Count == 0) errors.Add("Serials must contain at least one serial.");
        if (formatCode.Length == 0) errors.Add("PrintFormatCode is required.");
        if (formatCode.Length > 50) errors.Add("PrintFormatCode must not be longer than 50 characters.");

        if (errors.Count > 0)
        {
            throw TeamYarHelper.Validation(errors);
        }

        var hasId = int.TryParse(formatCode, out var formatId);

        var formatExists = await context.PrintFormats.AsNoTracking()
                                        .AnyAsync(f => f.Name == formatCode || (hasId && f.Id == formatId), cancellationToken);

        if (!formatExists)
        {
            throw TeamYarHelper.NotFound($"Print format '{formatCode}' not found.");
        }

        var found = await TeamYarHelper.GetActivePrintSerialsAsync(context, serials, cancellationToken);
        var missing = serials.Where(s => !found.Contains(s)).ToList();

        if (missing.Count > 0)
        {
            throw TeamYarHelper.NotFound($"Serial(s) not found or revoked: {TeamYarHelper.Quote(missing)}.");
        }

        using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        try
        {
            await context.Prints
                         .Where(p => serials.Contains(p.ProductSerial!) && (p.SoftDelete == 0 || p.SoftDelete == null))
                         .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.PrintType, formatCode), cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return new() { Result = true };
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            logger.LogError(ex, "TeamYar SetPrintFormat failed. CommandUniqueId: {CommandUniqueId}", request.CommandUniqueId);
            throw;
        }
    }
}
