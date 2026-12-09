-- Ejecutar en la base de datos ServiAuto después del script original del equipo.
CREATE OR ALTER PROCEDURE dbo.sp_ServiAuto_EliminarVehiculo
    @IdVehiculo int
AS
BEGIN
    DELETE FROM dbo.Vehiculos WHERE IdVehiculo = @IdVehiculo;
    IF @@ROWCOUNT = 0 THROW 50001, 'El vehículo ya no existe.', 1;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ServiAuto_ActualizarFichaRepuesto
    @IdRepuesto int,
    @Codigo nvarchar(4000),
    @Nombre nvarchar(4000),
    @Precio decimal(19, 2)
AS
BEGIN
    UPDATE dbo.Repuestos SET Codigo = @Codigo, Nombre = @Nombre, Precio = @Precio
    WHERE IdRepuesto = @IdRepuesto;
    IF @@ROWCOUNT = 0 THROW 50002, 'El repuesto ya no existe.', 1;
END;
GO
