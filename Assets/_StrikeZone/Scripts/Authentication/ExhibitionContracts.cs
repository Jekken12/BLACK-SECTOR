using System;

namespace StrikeZone
{
    [Serializable] public sealed class ExhibitionIdentity
    {
        public long id;
        public string usuario, alias, rol, fechaRegistro, ultimoAcceso;
        public bool invitado;
    }
    [Serializable] public sealed class ExhibitionStatus
    {
        public string estado, sqlite, servidor, database;
        public int registrados, activos, invitados;
    }
    [Serializable] public sealed class ExhibitionUsers
    {
        public ExhibitionIdentity[] usuarios;
        public int total;
    }
}
