import 'dart:io';
import 'dart:typed_data';

void main() {
  final file = File('hello.dill');
  final bytes = file.readAsBytesSync();
  final size = bytes.length;
  final data = ByteData.sublistView(Uint8List.fromList(bytes));
  
  print('=== Component Index (from end of file) ===');
  
  // Based on Dart SDK binary_ast_to_text.dart and kernel binary format:
  // The index at end is:
  // - binaryOffsetForSourceTable (UInt32)
  // - binaryOffsetForConstantTable (UInt32) 
  // - binaryOffsetForConstantTableIndex (UInt32)
  // - binaryOffsetForCanonicalNames (UInt32)
  // - binaryOffsetForMetadataPayloads (UInt32)
  // - binaryOffsetForMetadataMappings (UInt32)
  // - binaryOffsetForStringTable (UInt32)
  // - binaryOffsetForStartOfComponentIndex (UInt32)
  // - mainMethodReference (UInt32)
  // - NonNullableByDefaultCompiledMode (UInt32)
  // - libraryOffsets[libraryCount+1] (UInt32 array)
  // - libraryCount (UInt32)
  // - componentFileSizeInBytes (UInt32)
  
  int pos = size - 4;
  final componentFileSize = data.getUint32(pos, Endian.big);
  print('componentFileSizeInBytes: $componentFileSize');
  
  pos -= 4;
  final libraryCount = data.getUint32(pos, Endian.big);
  print('libraryCount: $libraryCount');
  
  // Skip library offsets (libraryCount + 1)
  pos -= 4 * (libraryCount + 1);
  print('After library offsets, pos = $pos');
  
  pos -= 4;
  final nnbdMode = data.getUint32(pos, Endian.big);
  print('NonNullableByDefaultCompiledMode: $nnbdMode');
  
  pos -= 4;
  final mainMethodRef = data.getUint32(pos, Endian.big);
  print('mainMethodReference: $mainMethodRef');
  
  pos -= 4;
  final startOfComponentIndex = data.getUint32(pos, Endian.big);
  print('binaryOffsetForStartOfComponentIndex: $startOfComponentIndex');
  
  pos -= 4;
  final stringTableOffset = data.getUint32(pos, Endian.big);
  print('binaryOffsetForStringTable: $stringTableOffset');
  
  pos -= 4;
  final metadataMappings = data.getUint32(pos, Endian.big);
  print('binaryOffsetForMetadataMappings: $metadataMappings');
  
  pos -= 4;
  final metadataPayloads = data.getUint32(pos, Endian.big);
  print('binaryOffsetForMetadataPayloads: $metadataPayloads');
  
  pos -= 4;
  final canonicalNames = data.getUint32(pos, Endian.big);
  print('binaryOffsetForCanonicalNames: $canonicalNames');
  
  pos -= 4;
  final constantTableIndex = data.getUint32(pos, Endian.big);
  print('binaryOffsetForConstantTableIndex: $constantTableIndex');
  
  pos -= 4;
  final constantTable = data.getUint32(pos, Endian.big);
  print('binaryOffsetForConstantTable: $constantTable');
  
  pos -= 4;
  final sourceTable = data.getUint32(pos, Endian.big);
  print('binaryOffsetForSourceTable: $sourceTable');
  
  print('\n=== String Table Analysis ===');
  print('String table offset: $stringTableOffset');
  
  // String table format:
  // UInt30 numStrings
  // UInt30[numStrings+1] offsets into utf8 bytes
  // UTF8 bytes
  
  int strPos = stringTableOffset;
  int numStrings = readUInt30(bytes, strPos);
  int bytesRead = uInt30Size(bytes, strPos);
  strPos += bytesRead;
  print('Number of strings: $numStrings');
  
  // Read offsets
  final offsets = <int>[];
  for (int i = 0; i <= numStrings; i++) {
    final offset = readUInt30(bytes, strPos);
    offsets.add(offset);
    strPos += uInt30Size(bytes, strPos);
  }
  print('Offsets table ends at: $strPos');
  print('First 10 offsets: ${offsets.take(10).toList()}');
  
  final utf8Start = strPos;
  print('UTF8 data starts at: $utf8Start');
  
  // Read strings
  print('\nFirst 20 strings:');
  for (int i = 0; i < 20 && i < numStrings; i++) {
    final start = utf8Start + offsets[i];
    final end = utf8Start + offsets[i + 1];
    if (start < size && end <= size) {
      final strBytes = bytes.sublist(start, end);
      try {
        final str = String.fromCharCodes(strBytes);
        print('  [$i]: "${str.length > 50 ? str.substring(0, 50) + "..." : str}"');
      } catch (e) {
        print('  [$i]: <binary ${end - start} bytes>');
      }
    }
  }
  
  print('\n=== Canonical Names Analysis ===');
  print('Canonical names offset: $canonicalNames');
  
  // Canonical names format:
  // UInt30 numNames
  // For each name:
  //   UInt30 parent (index, 0 = root)
  //   UInt30 nameIndex (into string table)
  
  int cnPos = canonicalNames;
  final numNames = readUInt30(bytes, cnPos);
  cnPos += uInt30Size(bytes, cnPos);
  print('Number of canonical names: $numNames');
  
  // Read first few
  print('First 30 canonical names:');
  for (int i = 0; i < 30 && i < numNames; i++) {
    final parent = readUInt30(bytes, cnPos);
    cnPos += uInt30Size(bytes, cnPos);
    final nameIdx = readUInt30(bytes, cnPos);
    cnPos += uInt30Size(bytes, cnPos);
    
    // Get string
    String name = '';
    if (nameIdx < numStrings) {
      final start = utf8Start + offsets[nameIdx];
      final end = utf8Start + offsets[nameIdx + 1];
      if (start < size && end <= size) {
        name = String.fromCharCodes(bytes.sublist(start, end));
      }
    }
    print('  [$i]: parent=$parent, nameIdx=$nameIdx, name="$name"');
  }
}

int readUInt30(List<int> bytes, int pos) {
  int byte1 = bytes[pos];
  if (byte1 < 0x80) {
    return byte1;
  } else if (byte1 < 0xC0) {
    return ((byte1 & 0x3F) << 8) | bytes[pos + 1];
  } else {
    return ((byte1 & 0x3F) << 24) | 
           (bytes[pos + 1] << 16) | 
           (bytes[pos + 2] << 8) | 
           bytes[pos + 3];
  }
}

int uInt30Size(List<int> bytes, int pos) {
  int byte1 = bytes[pos];
  if (byte1 < 0x80) return 1;
  if (byte1 < 0xC0) return 2;
  return 4;
}
