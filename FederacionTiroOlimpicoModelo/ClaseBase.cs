using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace FederacionTiroOlimpicoModelo
{
    public abstract class ClaseBase
    {
        [Key]
        public Guid Id { get; set; } = Guid.NewGuid();
    }
}
