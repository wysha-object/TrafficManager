const path = require('path')
const MOD = require('./mod.json')
const MiniCssExtractPlugin = require('mini-css-extract-plugin')
const { CSSPresencePlugin } = require('./tools/css-presence')
const TerserPlugin = require('terser-webpack-plugin')
const gray = (text) => `\x1b[90m${text}\x1b[0m`

const CSII_USERDATAPATH = process.env.CSII_USERDATAPATH

if (!CSII_USERDATAPATH) {
  throw 'CSII_USERDATAPATH environment variable is not set, ensure the CSII Modding Toolchain is installed correctly'
}

const OUTPUT_DIR = `${CSII_USERDATAPATH}\\Mods\\${MOD.id}`

const banner = `
 * Cities: Skylines II UI Module
 *
 * Id: ${MOD.id}
 * Author: ${MOD.author}
 * Version: ${MOD.version}
 * Dependencies: ${MOD.dependencies.join(',')}
`

module.exports = {
  entry: {
    [MOD.id]: './src/index.tsx',
  },
  experiments: {
    outputModule: true,
  },
  externals: {
    'cohtml/cohtml': 'cohtml/cohtml',
    'cs2/api': 'cs2/api',
    'cs2/bindings': 'cs2/bindings',
    'cs2/input': 'cs2/input',
    'cs2/l10n': 'cs2/l10n',
    'cs2/modding': 'cs2/modding',
    'cs2/ui': 'cs2/ui',
    'cs2/utils': 'cs2/utils',
    react: 'React',
    'react-dom': 'ReactDOM',
  },
  externalsType: 'window',
  mode: 'production',
  module: {
    rules: [
      {
        issuer: /\.[jt]sx?$/,
        test: /\.svg$/,
        use: [
          {
            loader: '@svgr/webpack',
            options: {
              icon: true,
            },
          },
        ],
      },
      {
        exclude: /node_modules/,
        test: /\.tsx?$/,
        use: 'ts-loader',
      },
      {
        include: path.join(__dirname, 'src'),
        test: /\.s?css$/,
        use: [
          MiniCssExtractPlugin.loader,
          {
            loader: 'css-loader',
            options: {
              importLoaders: 1,
              modules: {
                auto: true,
                exportLocalsConvention: 'camelCase',
                localIdentName: '[local]_[hash:base64:3]',
              },
              url: true,
            },
          },
          'sass-loader',
        ],
      },
      {
        generator: {
          filename: 'images/[name][ext][query]',
        },
        test: /\.(png|jpe?g|gif)$/i,
        type: 'asset/resource',
      },
    ],
  },
  optimization: {
    minimize: true,
    minimizer: [
      new TerserPlugin({
        extractComments: {
          banner: () => banner,
        },
      }),
    ],
  },
  output: {
    library: {
      type: 'module',
    },
    path: path.resolve(__dirname, OUTPUT_DIR),
    publicPath: `coui://ui-mods/`,
  },
  plugins: [
    new MiniCssExtractPlugin(),
    new CSSPresencePlugin(),
    {
      apply(compiler) {
        let runCount = 0
        compiler.hooks.done.tap('AfterDonePlugin', (stats) => {
          console.log(stats.toString({ colors: true }))
          console.log(`\n🔨 ${!runCount++ ? 'Built' : 'Updated'} ${MOD.id}`)
          console.log('   ' + gray(OUTPUT_DIR) + '\n')
        })
      },
    },
  ],
  resolve: {
    alias: {
      'mod.json': path.resolve(__dirname, 'mod.json'),
    },
    extensions: ['.tsx', '.ts', '.js'],
    modules: ['node_modules', path.join(__dirname, 'src')],
  },
  stats: 'none',
}
