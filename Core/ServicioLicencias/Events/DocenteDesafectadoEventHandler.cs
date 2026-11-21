using Domain.Docentes.DomainEvents;
using Domain.Licencias;
using Domain.Shared;
using MediatR;

namespace Core.ServicioLicencias.Events;

/// <summary>
/// Al desafectar a un docente, cierra sus licencias abiertas: rechaza las pendientes y finaliza las
/// que están en curso, con hoy como reintegro (una ya vencida conserva su fin real).
/// </summary>
/// <remarks>
/// <para>
/// Las licencias son otro agregado y la baja no las puede tocar desde <c>Docente</c>. Antes el evento
/// no tenía handler: el docente quedaba dado de baja con una solicitud esperando aprobación o con una
/// licencia activa que nadie iba a cerrar.
/// </para>
/// <para>
/// Una licencia aprobada que todavía no empezó no tiene cierre posible; <c>ServicioDocente</c> rechaza
/// la baja en ese caso, así que acá no llega. No guarda por su cuenta: el cierre se persiste en el
/// mismo guardado que desafecta.
/// </para>
/// </remarks>
internal class DocenteDesafectadoEventHandler : INotificationHandler<DocenteDesafectadoDomainEvent>
{
	private const string OBSERVACION_RECHAZO = "Rechazada por la desafectación del docente.";

	private readonly IUnitOfWork _unitOfWork;


	public DocenteDesafectadoEventHandler(IUnitOfWork unitOfWork)
	{
		_unitOfWork = unitOfWork;
	}

	public async Task Handle(DocenteDesafectadoDomainEvent notification, CancellationToken cancellationToken)
	{
		var licencias = await _unitOfWork.Licencias.BuscarLicenciasDeDocenteAsync(notification.DocenteID);

		foreach (var licencia in licencias)
		{
			if (licencia.Estado == Estado.Pendiente)
			{
				licencia.RechazarLicencia(OBSERVACION_RECHAZO);
			}
			else if (licencia.Estado == Estado.Activa && licencia.Periodo.HaIniciado())
			{
				licencia.FinalizarLicencia();
			}
		}
	}
}
