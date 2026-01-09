import 'dart:io';
import 'package:kernel/kernel.dart';
import 'package:kernel/binary/ast_from_binary.dart';

void main(List<String> args) async {
  final file = File(args.isEmpty ? 'hello.dill' : args[0]);
  final bytes = file.readAsBytesSync();
  
  print('File size: ${bytes.length} bytes');
  print('');
  
  // Load component using official Dart kernel library
  final component = loadComponentFromBytes(bytes);
  
  print('=== Component loaded via kernel library ===');
  print('Libraries: ${component.libraries.length}');
  print('');
  
  for (int i = 0; i < component.libraries.length; i++) {
    final lib = component.libraries[i];
    print('Library $i: ${lib.importUri}');
    print('  fileUri: ${lib.fileUri}');
    print('  name: ${lib.name}');
    print('  classes: ${lib.classes.length}');
    print('  procedures: ${lib.procedures.length}');
    print('  fields: ${lib.fields.length}');
    print('  typedefs: ${lib.typedefs.length}');
    
    for (final proc in lib.procedures) {
      print('    procedure: ${proc.name.text}');
      print('      kind: ${proc.kind}');
      print('      hasBody: ${proc.function?.body != null}');
      if (proc.function?.body != null) {
        print('      bodyType: ${proc.function!.body.runtimeType}');
      }
    }
  }
  
  print('');
  print('Main method: ${component.mainMethod}');
  if (component.mainMethod != null) {
    print('  library: ${component.mainMethod!.enclosingLibrary.importUri}');
    print('  name: ${component.mainMethod!.name.text}');
  }
}
