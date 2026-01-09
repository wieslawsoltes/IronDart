import 'dart:io';
import 'dart:typed_data';

void main(List<String> args) {
  final file = File(args.isEmpty ? 'hello.dill' : args[0]);
  final bytes = file.readAsBytesSync();
  
  // Library 0 (hello.dart) starts at offset 19
  // Procedure at offset 36
  // FunctionNode at offset 49
  
  print('=== Detailed FunctionNode Parse ===');
  var offset = 49;
  
  // FunctionNode tag
  final tag = bytes[offset++];
  print('tag: $tag (expected 3 for FunctionNode)');
  
  // fileOffset
  final fileOffset = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('fileOffset: $fileOffset');
  
  // fileEndOffset
  final fileEndOffset = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('fileEndOffset: $fileEndOffset');
  
  // asyncMarker
  final asyncMarker = bytes[offset++];
  print('asyncMarker: $asyncMarker');
  
  // dartAsyncMarker
  final dartAsyncMarker = bytes[offset++];
  print('dartAsyncMarker: $dartAsyncMarker');
  
  // typeParameters count
  final typeParamCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('typeParamCount: $typeParamCount');
  
  // For format v125+: totalParameterCount
  final totalParamCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('totalParamCount: $totalParamCount');
  
  // requiredParameterCount
  final requiredParamCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('requiredParamCount: $requiredParamCount');
  
  // positionalParameterCount
  final positionalCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('positionalCount: $positionalCount');
  
  // namedParameterCount
  final namedCount = readUInt30(bytes, offset);
  offset += getUInt30Size(bytes[offset]);
  print('namedCount: $namedCount');
  
  // Now return type
  print('');
  print('Next byte at offset $offset (return type tag):');
  print('  byte: ${bytes[offset]} (0x${bytes[offset].toRadixString(16)})');
  
  // Known type tags:
  // 0 = BottomType
  // 1 = InvalidType
  // 2 = DynamicType
  // 3 = VoidType
  // 4 = NeverType
  // 5 = NullType
  // 6 = InterfaceType
  // 7 = SimpleInterfaceType
  // 8 = FunctionType
  // 9 = SimpleFunctionType
  // 10 = TypeParameterType
  // 14 = TypedefType
  // 15 = FutureOrType
  // 18 = RecordType
  // 92 = ExtensionType?
  
  if (bytes[offset] == 3) {
    print('  -> VoidType (expected for main())');
    offset++;
  }
  
  // emittedValueType (Option)
  final hasEmittedValueType = bytes[offset++];
  print('hasEmittedValueType: $hasEmittedValueType');
  
  // redirectingFactoryTarget (Option)
  final hasRedirectingFactoryTarget = bytes[offset++];
  print('hasRedirectingFactoryTarget: $hasRedirectingFactoryTarget');
  
  // body (Option<Statement>)
  final hasBody = bytes[offset++];
  print('hasBody: $hasBody');
  
  if (hasBody == 1) {
    print('');
    print('=== Body Statement ===');
    print('Next bytes (statement):');
    for (int i = 0; i < 30 && offset + i < bytes.length; i++) {
      print('  [$i] offset ${offset + i}: 0x${bytes[offset + i].toRadixString(16).padLeft(2, '0')} (${bytes[offset + i]})');
    }
  }
}

int readUInt30(List<int> bytes, int offset) {
  var byte = bytes[offset];
  if (byte < 0x80) return byte;
  if (byte < 0xC0) {
    return ((byte & 0x3F) << 8) | bytes[offset + 1];
  }
  return ((byte & 0x3F) << 24) | 
         (bytes[offset + 1] << 16) |
         (bytes[offset + 2] << 8) |
         bytes[offset + 3];
}

int getUInt30Size(int firstByte) {
  if (firstByte < 0x80) return 1;
  if (firstByte < 0xC0) return 2;
  return 4;
}
