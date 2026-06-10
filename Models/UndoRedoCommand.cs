namespace WpfResxTranslator.Models;

public record UndoRedoCommand(
    int RowIndex,
    string ColumnName,
    string OldValue,
    string NewValue
);
