// dump_dill.dart - Dump structure of a .dill file
import 'dart:io';
import 'package:kernel/kernel.dart';
import 'package:kernel/binary/ast_from_binary.dart';

void main() {
  final file = File('compiled/hello.dill');
  final bytes = file.readAsBytesSync();
  
  final component = loadComponentFromBytes(bytes);
  
  print('=== Component ===');
  print('Format version: ${component.mode}');
  print('Libraries: ${component.libraries.length}');
  print('');
  
  // Find the user library (not dart: core libs)
  for (final lib in component.libraries) {
    final uri = lib.importUri.toString();
    if (!uri.startsWith('dart:')) {
      print('=== Library: $uri ===');
      print('Name: ${lib.name}');
      print('FileUri: ${lib.fileUri}');
      print('Classes: ${lib.classes.length}');
      print('Procedures: ${lib.procedures.length}');
      print('Fields: ${lib.fields.length}');
      print('');
      
      for (final procedure in lib.procedures) {
        print('  Procedure: ${procedure.name}');
        print('  Kind: ${procedure.kind}');
        print('  IsStatic: ${procedure.isStatic}');
        if (procedure.function != null) {
          print('  AsyncMarker: ${procedure.function!.asyncMarker}');
          print('  Body type: ${procedure.function!.body?.runtimeType}');
          _dumpBody(procedure.function!.body, '    ');
        }
        print('');
      }
      
      for (final cls in lib.classes) {
        print('  Class: ${cls.name}');
        print('  Fields: ${cls.fields.length}');
        print('  Methods: ${cls.procedures.length}');
        print('  Constructors: ${cls.constructors.length}');
        print('');
      }
    }
  }
  
  // Also print main method reference
  print('=== Main Method ===');
  if (component.mainMethod != null) {
    print('Main: ${component.mainMethod!.name}');
    print('In library: ${component.mainMethod!.enclosingLibrary?.importUri}');
  }
}

void _dumpBody(Statement? body, String indent) {
  if (body == null) return;
  
  if (body is Block) {
    print('${indent}Block with ${body.statements.length} statements:');
    for (final stmt in body.statements) {
      _dumpStatement(stmt, '$indent  ');
    }
  } else {
    _dumpStatement(body, indent);
  }
}

void _dumpStatement(Statement stmt, String indent) {
  print('$indent${stmt.runtimeType}');
  
  if (stmt is ExpressionStatement) {
    _dumpExpression(stmt.expression, '$indent  ');
  } else if (stmt is ReturnStatement) {
    if (stmt.expression != null) {
      _dumpExpression(stmt.expression!, '$indent  ');
    }
  } else if (stmt is VariableDeclaration) {
    print('${indent}  name: ${stmt.name}');
    if (stmt.initializer != null) {
      _dumpExpression(stmt.initializer!, '$indent  ');
    }
  } else if (stmt is IfStatement) {
    print('${indent}  condition:');
    _dumpExpression(stmt.condition, '$indent    ');
    print('${indent}  then:');
    _dumpStatement(stmt.then, '$indent    ');
    if (stmt.otherwise != null) {
      print('${indent}  otherwise:');
      _dumpStatement(stmt.otherwise!, '$indent    ');
    }
  } else if (stmt is Block) {
    _dumpBody(stmt, indent);
  }
}

void _dumpExpression(Expression expr, String indent) {
  print('$indent${expr.runtimeType}');
  
  if (expr is StaticInvocation) {
    print('${indent}  target: ${expr.target.name}');
    print('${indent}  in: ${expr.target.enclosingLibrary?.importUri}');
    for (int i = 0; i < expr.arguments.positional.length; i++) {
      print('${indent}  arg[$i]:');
      _dumpExpression(expr.arguments.positional[i], '$indent    ');
    }
  } else if (expr is InstanceInvocation) {
    print('${indent}  name: ${expr.name}');
    print('${indent}  receiver:');
    _dumpExpression(expr.receiver, '$indent    ');
    for (int i = 0; i < expr.arguments.positional.length; i++) {
      print('${indent}  arg[$i]:');
      _dumpExpression(expr.arguments.positional[i], '$indent    ');
    }
  } else if (expr is MethodInvocation) {
    print('${indent}  name: ${expr.name}');
  } else if (expr is StringLiteral) {
    print('${indent}  value: "${expr.value}"');
  } else if (expr is IntLiteral) {
    print('${indent}  value: ${expr.value}');
  } else if (expr is VariableGet) {
    print('${indent}  variable: ${expr.variable.name}');
  } else if (expr is StringConcatenation) {
    print('${indent}  parts: ${expr.expressions.length}');
    for (int i = 0; i < expr.expressions.length; i++) {
      _dumpExpression(expr.expressions[i], '$indent    ');
    }
  } else if (expr is ListLiteral) {
    print('${indent}  elements: ${expr.expressions.length}');
    for (final e in expr.expressions) {
      _dumpExpression(e, '$indent    ');
    }
  } else if (expr is InstanceGet) {
    print('${indent}  name: ${expr.name}');
    print('${indent}  receiver:');
    _dumpExpression(expr.receiver, '$indent    ');
  } else if (expr is FunctionExpression) {
    print('${indent}  FunctionExpression body:');
    _dumpBody(expr.function.body, '$indent    ');
  }
}
