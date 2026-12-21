const webpackMerge = require("webpack-merge");

const baseWebpackConfig = require("@kentico/xperience-webpack-config");

// orgName/projectName must match RegisterClientModule in ReportingAdminModule.cs and AdminOrgName/ProjectName in the csproj;
// devServer.port must match the example site's CMSAdminClientModuleSettings.
module.exports = (opts, argv) => {
  const baseConfig = (webpackConfigEnv, argv) =>
    baseWebpackConfig({
      orgName: "xperience-community",
      projectName: "reporting",
      webpackConfigEnv: webpackConfigEnv,
      argv: argv,
    });

  const projectConfig = {
    module: {
      rules: [
        {
          test: /\.(js|ts)x?$/,
          exclude: [/node_modules/],
          loader: "babel-loader",
        },
      ],
    },
    output: {
      clean: true,
      // Lazy chunks (amCharts) get names apart from entry.kxh.*.js, the one file the admin loads.
      chunkFilename: "[name].chunk.[contenthash].js",
    },
    devServer: {
      port: 3012,
    },
  };

  return webpackMerge.merge(projectConfig, baseConfig(opts, argv));
};
