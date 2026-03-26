-- =============================================
-- Script: Obtener Datos para Plantilla de Certificado por IdVenta
-- Descripción: Retorna todos los datos necesarios para generar un certificado
--              desde una venta existente, incluyendo datos del cliente, interviniente,
--              método de pago y documento certificado.
-- Parámetro: @IdVentas (GUID) - ID de la venta
-- 
-- USO:
--   1. Como script directo: Cambiar el valor de @IdVentas en la línea 9
--   2. Como procedimiento almacenado: Descomentar el código al final del archivo
-- =============================================

DECLARE @IdVentas UNIQUEIDENTIFIER = '039e28ac-c504-4c66-b0e7-2673e5c54b8a'; -- Cambiar por el ID de venta deseado

-- Constante para tipo de documento certificado
DECLARE @IdCatTipoDocumentoCertificado NVARCHAR(100) = 'CERTIFICADO';

-- Consulta principal que obtiene todos los datos necesarios
SELECT 
    -- ==========================================
    -- DATOS DE LA VENTA
    -- ==========================================
    v.IdVentas,
    v.IdPlan,
    v.Monto AS PrecioMensual,
    v.IdCatEstado AS EstadoVentaCodigo,
    v.IdClienteTipoContratante,
    v.IdClienteTipoTitular,
    v.IdIntervinienteTipoFacturacion,
    
    -- ==========================================
    -- CÁLCULO DE idTipoCliente
    -- ==========================================
    CASE 
        WHEN v.IdClienteTipoContratante = v.IdClienteTipoTitular THEN 1
        ELSE 2
    END AS idTipoCliente,
    
    -- ==========================================
    -- DATOS DEL CLIENTE TITULAR (Interviniente)
    -- ==========================================
    iTitular.Nombres AS SoloNombres,
    iTitular.Apellidos AS SoloApellidos,
    CASE 
        WHEN ISNULL(iTitular.Nombres, '') <> '' OR ISNULL(iTitular.Apellidos, '') <> ''
        THEN LTRIM(RTRIM(ISNULL(iTitular.Nombres, '') + ' ' + ISNULL(iTitular.Apellidos, '')))
        ELSE iTitular.RazonSocial
    END AS NombresCompletos,
    iTitular.NumeroIdentificacion AS NumeroIdentificacion,
    iTitular.IdCatTipoIdentificacion AS TipoIdentificacion,
    iTitular.IdCatTipoIdentificacion AS TipoIdentificacion2,
    cTitular.FechaNacimiento AS FechaNacimiento,
    
    -- ==========================================
    -- DATOS DEL INTERVINIENTE DE FACTURACIÓN
    -- ==========================================
    iFacturacion.NumeroIdentificacion AS NumeroIdentificacion2,
    
    -- ==========================================
    -- DATOS DEL DOCUMENTO CERTIFICADO
    -- ==========================================
    d.NumeroCertificado,
    CASE 
        WHEN d.NumeroCertificado IS NOT NULL 
        THEN 'POL-' + d.NumeroCertificado
        ELSE NULL
    END AS NumeroPoliza,
    d.IdGeneradoPorUsuario,
    
    -- ==========================================
    -- DATOS DEL MÉTODO DE PAGO (JSON)
    -- ==========================================
    -- Extraer idTipoPago del JSON
    CASE 
        WHEN mp.InformacionMetodoPago IS NOT NULL
        THEN CAST(
            CASE 
                WHEN JSON_VALUE(mp.InformacionMetodoPago, '$.idTipoPago') IS NOT NULL
                THEN JSON_VALUE(mp.InformacionMetodoPago, '$.idTipoPago')
                ELSE '1'
            END AS BIGINT
        )
        ELSE 1
    END AS idTipoPago,
    
    -- Extraer TipoCuenta del JSON (puede estar en TransferenciaBancaria o directamente)
    CASE 
        WHEN JSON_VALUE(mp.InformacionMetodoPago, '$.TransferenciaBancaria.TipoCuenta') IS NOT NULL
        THEN JSON_VALUE(mp.InformacionMetodoPago, '$.TransferenciaBancaria.TipoCuenta')
        WHEN JSON_VALUE(mp.InformacionMetodoPago, '$.TipoCuenta') IS NOT NULL
        THEN JSON_VALUE(mp.InformacionMetodoPago, '$.TipoCuenta')
        ELSE NULL
    END AS TipoCuenta,
    
    -- Extraer NumeroCuenta del JSON (puede estar en TransferenciaBancaria o directamente)
    CASE 
        WHEN JSON_VALUE(mp.InformacionMetodoPago, '$.TransferenciaBancaria.NumeroCuenta') IS NOT NULL
        THEN JSON_VALUE(mp.InformacionMetodoPago, '$.TransferenciaBancaria.NumeroCuenta')
        WHEN JSON_VALUE(mp.InformacionMetodoPago, '$.NumeroCuenta') IS NOT NULL
        THEN JSON_VALUE(mp.InformacionMetodoPago, '$.NumeroCuenta')
        ELSE NULL
    END AS NumeroCuenta,
    
    -- JSON completo del método de pago para referencia
    mp.InformacionMetodoPago AS InformacionMetodoPagoCompleta,
    
    -- ==========================================
    -- INFORMACIÓN ADICIONAL PARA DEBUGGING
    -- ==========================================
    mp.IdCatTipoMetodoPago AS TipoMetodoPago,
    mp.IdMetodosPago AS IdMetodoPago,
    d.IdDocumentos AS IdDocumento,
    d.IdCatTipoDocumento AS TipoDocumento,
    d.IdCatEstadoDocumento AS EstadoDocumento
    
FROM Ventas.Ventas v
    -- JOIN con Cliente Titular
    INNER JOIN Clientes.Clientes cTitular 
        ON cTitular.IdClientes = v.IdClienteTipoTitular 
        AND cTitular.Activo = 1
    
    -- JOIN con Interviniente Titular
    INNER JOIN Clientes.Intervinientes iTitular 
        ON iTitular.IdIntervinientes = cTitular.IdIntervinientes 
        AND iTitular.Activo = 1
    
    -- JOIN con Interviniente Facturación
    LEFT JOIN Clientes.Intervinientes iFacturacion 
        ON iFacturacion.IdIntervinientes = v.IdIntervinienteTipoFacturacion 
        AND iFacturacion.Activo = 1
    
    -- JOIN con Documento Certificado (puede no existir)
    LEFT JOIN Ventas.Documentos d 
        ON d.IdVentas = v.IdVentas 
        AND d.IdCatTipoDocumento = @IdCatTipoDocumentoCertificado
        AND d.Activo = 1
    
    -- JOIN con Método de Pago (prioridad: contratante, luego titular si no hay del contratante)
    OUTER APPLY (
        SELECT TOP 1 
            mp.IdMetodosPago,
            mp.IdCatTipoMetodoPago,
            mp.InformacionMetodoPago
        FROM Clientes.MetodosPago mp
        WHERE mp.Activo = 1
            AND (
                mp.IdClientes = v.IdClienteTipoContratante
                OR (
                    mp.IdClientes = v.IdClienteTipoTitular
                    AND v.IdClienteTipoContratante <> v.IdClienteTipoTitular
                    AND NOT EXISTS (
                        SELECT 1 
                        FROM Clientes.MetodosPago mp2 
                        WHERE mp2.IdClientes = v.IdClienteTipoContratante 
                        AND mp2.Activo = 1
                    )
                )
            )
        ORDER BY 
            CASE WHEN mp.IdClientes = v.IdClienteTipoContratante THEN 1 ELSE 2 END,
            mp.FechaCreacion DESC
    ) mp

WHERE v.IdVentas = @IdVentas
    AND v.Activo = 1;

-- =============================================
-- RESULTADO ESPERADO:
-- Este script retorna una fila con todos los campos necesarios para construir
-- el GenerarCertificadoRequest, excepto:
-- - idEmpresa (debe venir del token JWT o del request)
-- - NombrePlan (debe obtenerse desde el servicio de catálogos usando idPlan e idEmpresa)
-- - HtmlCoberturas (se obtiene automáticamente en GenerarCertificadoCasoDeUso)
-- - DirectorioBase (se obtiene automáticamente del servicio de imágenes)
-- =============================================

-- =============================================
-- VERSIÓN COMO PROCEDIMIENTO ALMACENADO (Opcional)
-- Descomentar para crear como procedimiento almacenado
-- =============================================
/*
CREATE OR ALTER PROCEDURE Ventas.ObtenerDatosCertificadoPorVenta
    @IdVentas UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @IdCatTipoDocumentoCertificado NVARCHAR(100) = 'CERTIFICADO';
    
    SELECT 
        -- DATOS DE LA VENTA
        v.IdVentas,
        v.IdPlan,
        v.Monto AS PrecioMensual,
        v.IdCatEstado AS EstadoVentaCodigo,
        v.IdClienteTipoContratante,
        v.IdClienteTipoTitular,
        v.IdIntervinienteTipoFacturacion,
        
        -- CÁLCULO DE idTipoCliente
        CASE 
            WHEN v.IdClienteTipoContratante = v.IdClienteTipoTitular THEN 1
            ELSE 2
        END AS idTipoCliente,
        
        -- DATOS DEL CLIENTE TITULAR
        iTitular.Nombres AS SoloNombres,
        iTitular.Apellidos AS SoloApellidos,
        CASE 
            WHEN ISNULL(iTitular.Nombres, '') <> '' OR ISNULL(iTitular.Apellidos, '') <> ''
            THEN LTRIM(RTRIM(ISNULL(iTitular.Nombres, '') + ' ' + ISNULL(iTitular.Apellidos, '')))
            ELSE iTitular.RazonSocial
        END AS NombresCompletos,
        iTitular.NumeroIdentificacion AS NumeroIdentificacion,
        iTitular.IdCatTipoIdentificacion AS TipoIdentificacion,
        iTitular.IdCatTipoIdentificacion AS TipoIdentificacion2,
        cTitular.FechaNacimiento AS FechaNacimiento,
        
        -- DATOS DEL INTERVINIENTE DE FACTURACIÓN
        iFacturacion.NumeroIdentificacion AS NumeroIdentificacion2,
        
        -- DATOS DEL DOCUMENTO CERTIFICADO
        d.NumeroCertificado,
        CASE 
            WHEN d.NumeroCertificado IS NOT NULL 
            THEN 'POL-' + d.NumeroCertificado
            ELSE NULL
        END AS NumeroPoliza,
        d.IdGeneradoPorUsuario,
        
        -- DATOS DEL MÉTODO DE PAGO (JSON)
        CASE 
            WHEN mp.InformacionMetodoPago IS NOT NULL
            THEN CAST(
                CASE 
                    WHEN JSON_VALUE(mp.InformacionMetodoPago, '$.idTipoPago') IS NOT NULL
                    THEN JSON_VALUE(mp.InformacionMetodoPago, '$.idTipoPago')
                    ELSE '1'
                END AS BIGINT
            )
            ELSE 1
        END AS idTipoPago,
        
        CASE 
            WHEN JSON_VALUE(mp.InformacionMetodoPago, '$.TransferenciaBancaria.TipoCuenta') IS NOT NULL
            THEN JSON_VALUE(mp.InformacionMetodoPago, '$.TransferenciaBancaria.TipoCuenta')
            WHEN JSON_VALUE(mp.InformacionMetodoPago, '$.TipoCuenta') IS NOT NULL
            THEN JSON_VALUE(mp.InformacionMetodoPago, '$.TipoCuenta')
            ELSE NULL
        END AS TipoCuenta,
        
        CASE 
            WHEN JSON_VALUE(mp.InformacionMetodoPago, '$.TransferenciaBancaria.NumeroCuenta') IS NOT NULL
            THEN JSON_VALUE(mp.InformacionMetodoPago, '$.TransferenciaBancaria.NumeroCuenta')
            WHEN JSON_VALUE(mp.InformacionMetodoPago, '$.NumeroCuenta') IS NOT NULL
            THEN JSON_VALUE(mp.InformacionMetodoPago, '$.NumeroCuenta')
            ELSE NULL
        END AS NumeroCuenta,
        
        mp.InformacionMetodoPago AS InformacionMetodoPagoCompleta,
        mp.IdCatTipoMetodoPago AS TipoMetodoPago,
        mp.IdMetodosPago AS IdMetodoPago,
        d.IdDocumentos AS IdDocumento
        
    FROM Ventas.Ventas v
        INNER JOIN Clientes.Clientes cTitular 
            ON cTitular.IdClientes = v.IdClienteTipoTitular 
            AND cTitular.Activo = 1
        
        INNER JOIN Clientes.Intervinientes iTitular 
            ON iTitular.IdIntervinientes = cTitular.IdIntervinientes 
            AND iTitular.Activo = 1
        
        LEFT JOIN Clientes.Intervinientes iFacturacion 
            ON iFacturacion.IdIntervinientes = v.IdIntervinienteTipoFacturacion 
            AND iFacturacion.Activo = 1
        
        LEFT JOIN Ventas.Documentos d 
            ON d.IdVentas = v.IdVentas 
            AND d.IdCatTipoDocumento = @IdCatTipoDocumentoCertificado
            AND d.Activo = 1
        
        OUTER APPLY (
            SELECT TOP 1 
                mp.IdMetodosPago,
                mp.IdCatTipoMetodoPago,
                mp.InformacionMetodoPago
            FROM Clientes.MetodosPago mp
            WHERE mp.Activo = 1
                AND (
                    mp.IdClientes = v.IdClienteTipoContratante
                    OR (
                        mp.IdClientes = v.IdClienteTipoTitular
                        AND v.IdClienteTipoContratante <> v.IdClienteTipoTitular
                        AND NOT EXISTS (
                            SELECT 1 
                            FROM Clientes.MetodosPago mp2 
                            WHERE mp2.IdClientes = v.IdClienteTipoContratante 
                            AND mp2.Activo = 1
                        )
                    )
                )
            ORDER BY 
                CASE WHEN mp.IdClientes = v.IdClienteTipoContratante THEN 1 ELSE 2 END,
                mp.FechaCreacion DESC
        ) mp
    
    WHERE v.IdVentas = @IdVentas
        AND v.Activo = 1;
END;
GO

-- Ejemplo de uso del procedimiento almacenado:
-- EXEC Ventas.ObtenerDatosCertificadoPorVenta @IdVentas = '039e28ac-c504-4c66-b0e7-2673e5c54b8a';
*/
