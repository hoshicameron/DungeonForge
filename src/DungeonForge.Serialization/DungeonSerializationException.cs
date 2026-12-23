using System;
using System.Runtime.Serialization;

namespace DungeonForge.Serialization
{
    /// <summary>
    /// Thrown when serialized dungeon data cannot be read.
    /// </summary>
    /// <remarks>
    /// Deserialization fails loudly and specifically: an unsupported format version, a missing property, or a value that
    /// does not fit the domain model each produce this exception with a message naming the problem. Nothing is silently
    /// repaired, because a repaired dungeon is a different dungeon.
    /// </remarks>
    [Serializable]
    public sealed class DungeonSerializationException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="DungeonSerializationException"/> class.
        /// </summary>
        public DungeonSerializationException()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DungeonSerializationException"/> class.
        /// </summary>
        /// <param name="message">Description of the problem.</param>
        public DungeonSerializationException(string message)
            : base(message)
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="DungeonSerializationException"/> class.
        /// </summary>
        /// <param name="message">Description of the problem.</param>
        /// <param name="innerException">Underlying failure.</param>
        public DungeonSerializationException(string message, Exception innerException)
            : base(message, innerException)
        {
        }

        private DungeonSerializationException(SerializationInfo info, StreamingContext context)
            : base(info, context)
        {
        }
    }
}
