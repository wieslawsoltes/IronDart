// Use the Dart SDK's own kernel package to read the dill file
import 'dart:io';
import 'package:kernel/kernel.dart';
import 'package:kernel/binary/ast_from_binary.dart';

void main() async {
  final file = File('hello.dill');
  final bytes = file.readAsBytesSync();
  
  print('Loading component with SDK kernel...');
  final component = loadComponentFromBytes(bytes);
  
  print('\n=== Component Info ===');
  print('Libraries: ${component.libraries.length}');
  print('Main method: ${component.mainMethod}');
  
  print('\n=== String Table ===');
  // The string table should be in the component
  
  print('\n=== Libraries ===');
  for (var i = 0; i < component.libraries.length; i++) {
    final lib = component.libraries[i];
    print('\nLibrary $i: ${lib.importUri}');
    print('  Name: ${lib.name}');
    print('  Classes: ${lib.classes.length}');
    print('  Procedures: ${lib.procedures.length}');
    print('  Fields: ${lib.fields.length}');
    
    // Show the last library (user code) in detail
    if (lib.importUri.toString().contains('hello.dart')) {
      print('\n  === User Library Details ===');
      for (var proc in lib.procedures) {
        print('  Procedure: ${proc.name}');
        if (proc.function != null) {
          print('    Return type: ${proc.function!.returnType}');
          print('    Parameters: ${proc.function!.positionalParameters.map((p) => p.name).join(", ")}');
          print('    Body: ${proc.function!.body?.runtimeType}');
          
          // Print the body if it's simple
          final body = proc.function!.body;
          if (body != null) {
            print('    Body content: $body');
          }
        }
      }
    }
  }
}
